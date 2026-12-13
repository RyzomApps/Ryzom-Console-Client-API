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
    /// The shared plugin API (API.dll) is never loaded into the plugin context: it resolves
    /// from the default context, which keeps Plugin/IPlugin type identity across plugins.
    /// </remarks>
    public class PluginClassLoader : IClassLoader
    {
        private readonly IPluginLoader _pluginLoader;
        private readonly PluginDescriptionFile _description;
        private readonly DirectoryInfo _dataFolder;
        private readonly FileInfo _file;

        /// <summary>
        /// Per-plugin load context; null while the plugin is not loaded.
        /// </summary>
        public AssemblyLoadContext Context { get; private set; }

        public object Class { get; set; }
        private Plugin _pluginInit;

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

            Context = new AssemblyLoadContext($"plugin:{description.GetName()}");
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
        /// Resolve a dependency of the plugin assembly from the plugin's own folder.
        /// Shared assemblies already loaded in the default context (the plugin API) are
        /// not duplicated here - returning null falls back to the default context.
        /// </summary>
        private Assembly ResolvePluginDependency(AssemblyLoadContext context, AssemblyName name)
        {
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
                    // Already loaded as the shared API? Do not load a second copy.
                    foreach (var loaded in AssemblyLoadContext.Default.Assemblies)
                    {
                        if (string.Equals(loaded.GetName().Name, name.Name, StringComparison.OrdinalIgnoreCase))
                            return null;
                    }

                    return context.LoadFromAssemblyPath(file.FullName);
                }
            }

            return null;
        }

        /// <summary>
        /// Unload the plugin's assembly load context (its private dependencies become collectable).
        /// </summary>
        public void Close()
        {
            Context?.Unload();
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