using API.Exceptions;
using API.Helper;
using API.Plugins.Interfaces;
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.Loader;

namespace API.Plugins
{
    /// <summary>
    /// A ClassLoader for plugins. Each plugin gets its own AssemblyLoadContext so its
    /// private dependencies are isolated and per-plugin dependency versions can coexist.
    /// </summary>
    /// <remarks>
    /// Type identity rules:
    /// - API.dll always resolves from the default context (shared Plugin/IPlugin types).
    /// - Plugins that depend on each other (plugin.yml 'depend', transitively) share one
    ///   cluster context so cross-plugin casts like (PathFinderPlugin)GetPlugin("PathFinder")
    ///   work; a plugin assembly is never loaded twice in the process.
    /// - Independent plugins get their own collectible context; private third-party
    ///   dependencies load into the plugin's own context and unload with it.
    /// </remarks>
    public class PluginClassLoader : IClassLoader
    {
        private readonly IPluginLoader _pluginLoader;
        private readonly PluginDescriptionFile _description;
        private readonly DirectoryInfo _dataFolder;
        private readonly FileInfo _file;

        /// <summary>
        /// Load context of this plugin's main assembly (possibly shared with its
        /// dependency cluster); null while the plugin is not loaded.
        /// </summary>
        public AssemblyLoadContext Context { get; private set; }

        public object Class { get; set; }
        private Plugin _pluginInit;

        /// <summary>
        /// Cluster contexts for plugins with hard dependencies, keyed by cluster root name.
        /// </summary>
        private static readonly Dictionary<string, AssemblyLoadContext> _clusterContexts = new Dictionary<string, AssemblyLoadContext>(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Descriptions of all plugin main assemblies loaded so far (dependency clustering).
        /// Populated by RegisterDescription before a cluster member is loaded.
        /// </summary>
        private static readonly Dictionary<string, PluginDescriptionFile> _loadedDescriptions = new Dictionary<string, PluginDescriptionFile>(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Register a plugin's description before loading so dependency clusters can be
        /// resolved: a plugin whose hard-dependency is already registered (or loaded)
        /// joins that dependency's context instead of getting its own.
        /// PluginManager calls this for every candidate during the scan phase.
        /// </summary>
        public static void RegisterDescription(PluginDescriptionFile description)
        {
            lock (_lock)
            {
                _loadedDescriptions[description.GetName()] = description;
            }
        }

        private static readonly object _lock = new object();

        /// <summary>
        /// Constructor
        /// </summary>
        /// <param name="pluginLoader">plugin loader</param>
        /// <param name="description">plugin.yml information container</param>
        /// <param name="dataFolder">path to the data folder</param>
        /// <param name="file">path to the plugin file</param>
        public PluginClassLoader(IPluginLoader pluginLoader, PluginDescriptionFile description, DirectoryInfo dataFolder, FileInfo file)
        {
            _pluginLoader = pluginLoader;
            _description = description;
            _dataFolder = dataFolder;
            _file = file;

            Context = GetOrCreateMainContext(description);
            Context.Resolving += ResolvePluginDependency;

            var asm = Context.LoadFromAssemblyPath(file.FullName);

            var type = asm.GetType(description.GetMain());

            if (type == null)
                throw new InvalidPluginException($"Cannot find main class `{description.GetMain()}'");

            if (type.BaseType == typeof(Plugin))
                Class = Activator.CreateInstance(type) as Plugin;
            else
                throw new InvalidPluginException($"main class `{description.GetMain()}' does not extend Plugin");

            // Initialize it directly since there are no other class loaders used
            Initialize((Plugin)Class);
        }

        /// <summary>
        /// Initialize a plugin
        /// </summary>
        /// <param name="plugin">Plugin to initialize</param>
        public void Initialize(Plugin plugin)
        {
            Validate.NotNull(plugin, "Initializing plugin cannot be null");

            if (_pluginInit != null)
            {
                throw new ArgumentException("Plugin already initialized!", new Exception("Initial initialization"));
            }

            _pluginInit = plugin;

            plugin.Init(_pluginLoader, _pluginLoader.Handler, _description, _dataFolder, _file, this);
        }

        /// <summary>
        /// The load context a plugin's main assembly lives in. Plugins connected by hard
        /// dependencies (directly or transitively) share one cluster context so their types
        /// keep a single identity; independent plugins get their own collectible context.
        /// </summary>
        private static AssemblyLoadContext GetOrCreateMainContext(PluginDescriptionFile description)
        {
            var name = description.GetName();

            lock (_lock)
            {
                _loadedDescriptions[name] = description;

                // Join the context of a dependency that is registered or already loaded.
                foreach (var dep in description.GetDepend())
                {
                    if (_clusterContexts.TryGetValue(dep, out var existing))
                    {
                        _clusterContexts[name] = existing;
                        return existing;
                    }
                }

                // Registered or loaded plugins that (transitively) depend on this one
                // join its new context.
                var members = DependentsOf(name);
                if (members.Count == 0)
                    return new AssemblyLoadContext($"plugin:{name}");

                var context = new AssemblyLoadContext($"plugins:{name}");
                foreach (var member in members)
                {
                    _clusterContexts[member] = context;
                }
                _clusterContexts[name] = context;
                return context;
            }
        }

        /// <summary>
        /// All loaded plugin names that (transitively) hard-depend on <paramref name="name"/>.
        /// </summary>
        private static List<string> DependentsOf(string name)
        {
            var result = new List<string>();
            foreach (var pair in _loadedDescriptions)
            {
                if (HardDependsOn(pair.Key, name, new HashSet<string>(StringComparer.OrdinalIgnoreCase)))
                    result.Add(pair.Key);
            }
            return result;
        }

        private static bool HardDependsOn(string plugin, string target, HashSet<string> visited)
        {
            if (!visited.Add(plugin))
                return false;

            if (!_loadedDescriptions.TryGetValue(plugin, out var desc))
                return false;

            foreach (var dep in desc.GetDepend())
            {
                if (string.Equals(dep, target, StringComparison.OrdinalIgnoreCase))
                    return true;
                if (HardDependsOn(dep, target, visited))
                    return true;
            }
            return false;
        }

        /// <summary>
        /// Resolve a dependency of the plugin assembly. Shared code (the API, other
        /// plugins' main assemblies) falls back to its existing context; private
        /// third-party dependencies load from the plugin's own folder into its
        /// collectible context.
        /// </summary>
        private Assembly ResolvePluginDependency(AssemblyLoadContext context, AssemblyName name)
        {
            // Already loaded as shared code (the API or another plugin's main assembly)?
            // Do not load a second copy - type identity across plugins must hold.
            foreach (var loaded in AssemblyLoadContext.Default.Assemblies)
            {
                if (string.Equals(loaded.GetName().Name, name.Name, StringComparison.OrdinalIgnoreCase))
                    return null;
            }

            lock (_lock)
            {
                foreach (var cluster in _clusterContexts.Values)
                {
                    foreach (var loaded in cluster.Assemblies)
                    {
                        if (string.Equals(loaded.GetName().Name, name.Name, StringComparison.OrdinalIgnoreCase))
                            return null;
                    }
                }
            }

            var directory = _file.Directory;
            if (directory == null)
                return null;

            foreach (var file in directory.GetFiles("*.dll"))
            {
                AssemblyName candidate;
                try
                {
                    candidate = AssemblyName.GetAssemblyName(file.FullName);
                }
                catch (BadImageFormatException)
                {
                    continue;
                }

                if (string.Equals(candidate.Name, name.Name, StringComparison.OrdinalIgnoreCase))
                {
                    return context.LoadFromAssemblyPath(file.FullName);
                }
            }

            return null;
        }

        /// <summary>
        /// Unload the plugin's assembly load context (its private dependencies become
        /// collectable). Shared cluster contexts stay alive while other plugins use them.
        /// </summary>
        public void Close()
        {
            lock (_lock)
            {
                _loadedDescriptions.Remove(_description.GetName());
                _clusterContexts.Remove(_description.GetName());

                // Last member of the cluster gone? Unload it.
                var stillUsed = false;
                foreach (var other in _clusterContexts.Values)
                {
                    if (ReferenceEquals(other, Context))
                    {
                        stillUsed = true;
                        break;
                    }
                }

                if (!stillUsed && Context != null)
                    Context.Unload();
            }

            Context = null;
        }

        /// <summary>
        /// Get the plugin class
        /// </summary>
        /// <returns>plugin class</returns>
        public List<string> GetClasses()
        {
            return new List<string> { Class.ToString() };
        }
    }
}
