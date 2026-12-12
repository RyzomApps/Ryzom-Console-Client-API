/// <summary>
/// Modified 2026-12-12 by RCC/API agent (Winch Gate port maintenance):
/// MCP parity getters (connection state, startup args, chat queue, command catalogue,
/// db read/subscribe) and GetSessionInfo (account/shard/characters snapshot).
/// </summary>
///////////////////////////////////////////////////////////////////
// This file contains modified code from 'Ryzom - MMORPG Framework'
// http://dev.ryzom.com/projects/ryzom/
// which is released under GNU Affero General Public License.
// http://www.gnu.org/licenses/
// Copyright 2010 Winch Gate Property Limited
///////////////////////////////////////////////////////////////////
///////////////////////////////////////////////////////////////////
// This file contains modified code from 'Bukkit'
// https://github.com/Bukkit/Bukkit
// which is released under GNU General Public License v3.0.
// https://www.gnu.org/licenses/gpl-3.0.en.html
// Copyright 2021 Bukkit Team
///////////////////////////////////////////////////////////////////

using API.Client;
using API.Commands;
using API.Database;
using API.Inventory;
using API.Logger;
using API.Network;
using API.Network.Web;
using API.Plugins.Interfaces;
using API.Sheet;
using System;
using System.Collections.Generic;

namespace API
{
    /// <summary>
    /// Represents a client implementation.
    /// </summary>
    public interface IClient
    {
        /// <summary>
        /// Returns the primary logger associated with this client instance.
        /// </summary>
        /// <returns>Logger associated with this client</returns>
        ILogger GetLogger();

        /// <summary>
        /// Returns the network manager which controls the connection to the ryzom server.
        /// </summary>
        /// <returns>network manager associated with this client</returns>
        INetworkManager GetApiNetworkManager();

        /// <summary>
        /// Returns the management for dynamically generated text from servers
        /// </summary>
        /// <returns>management for dynamically generated text</returns>
        IStringManager GetApiStringManager();

        /// <summary>
        /// Returns the class that encapsulates the separate client database components
        /// </summary>
        /// <returns>the client database manager</returns>
        IDatabaseManager GetApiDatabaseManager();

        /// <summary>
        /// Returns the manager for all plugins of the client
        /// </summary>
        /// <returns>manager for all plugins</returns>
        IPluginManager GetPluginManager();

        /// <summary>
        /// Returns the class that manages all sheets
        /// </summary>
        /// <returns>Class to manage all sheets</returns>
        ISheetManager GetApiSheetManager();

        /// <summary>
        /// Returns the class that can generate sheets from strings and numbers
        /// </summary>
        /// <returns>Factory for SheetIds from names and ids</returns>
        ISheetIdFactory GetApiSheetIdFactory();

        /// <summary>
        /// Returns the class that gives direct access to inventory slots (bag, hands, and equip inventory).
        /// </summary>
        /// <returns>Class to manage inventory slots</returns>
        IInventoryManager GetApiInventoryManager();

        /// <summary>
        /// Returns the class that manages the bot chat (trading) sessions of the client.
        /// </summary>
        /// <returns>Class to manage bot chat trading</returns>
        API.BotChat.IBotChatManager GetApiBotChatManager();

        /// <summary>
        /// Returns the compass landmark manager (JOURNAL:ADD_COMPASS entries).
        /// </summary>
        /// <returns>Class that tracks the compass landmarks sent by the server.</returns>
        API.Compass.ICompassManager GetApiCompassManager();

        /// <summary>
        /// Returns the class that can request websites and images from the web.
        /// </summary>
        /// <returns>Class to request websites and images from the web.</returns>
        IWebTransfer GetWebTransfer();

        /// <summary>
        /// Online State
        /// </summary>
        /// <returns>true when the client has entered a game and is online</returns>
        bool IsInGame();

        /// <summary>
        /// Snapshot of the client connection state machine.
        /// The state machine advances on the client main thread; the read itself is a
        /// point-in-time snapshot and safe from any thread, but off-thread values may
        /// already be stale when consumed.
        /// </summary>
        /// <returns>the current API-level connection state</returns>
        API.Client.ApiConnectionState GetConnectionState();

        /// <summary>
        /// Convenience getter: GetConnectionState() == API.Client.ApiConnectionState.Connected.
        /// </summary>
        /// <returns>true when the connection is established and synchronized</returns>
        bool IsConnected();

        /// <summary>
        /// Raw process startup arguments, exactly as the client process was launched.
        /// Filled before any plugin loads, therefore safe to read from any thread.
        /// Deliberately unparsed: plugins interpret their own flags (e.g. a trust flag)
        /// so endpoint trust can be derived from the process, not from a config file.
        /// </summary>
        /// <returns>a defensive copy of the startup arguments, never null</returns>
        System.Collections.Generic.IReadOnlyList<string> GetStartupArguments();

        /// <summary>
        /// Read-only snapshot of the session identity: account and application server from
        /// config (known from start), the server's character list and shard names (empty
        /// until USER_CHARS arrives), and the configured character selection.
        /// Marshals to the client main thread; from worker threads it is blocking-safe.
        /// Never null; its list/string fields may be empty or null per field documentation.
        /// </summary>
        /// <returns>current session info snapshot</returns>
        API.Client.SessionInfo GetSessionInfo();

        /// <summary>
        /// True when the client pushes the user entity position to the server each server
        /// tick (ClientConfig.SendPosition). Without it, plugins writing Pos/Dir/Front move
        /// the local entity only.
        /// Main-thread getter; from worker threads call via InvokeOnMainThread.
        /// </summary>
        /// <returns>true when position push to the server is enabled</returns>
        bool IsPositionPushEnabled();

        /// <summary>
        /// Number of chat messages currently waiting in the client send queue.
        /// Main-thread getter; from worker threads call via InvokeOnMainThread.
        /// </summary>
        /// <returns>queue depth, 0 when the queue is empty</returns>
        int GetChatQueueDepth();

        /// <summary>
        /// Remaining time until the client chat queue may send its next line (throttle).
        /// Main-thread getter; from worker threads call via InvokeOnMainThread.
        /// </summary>
        /// <returns>time until the next free send slot, TimeSpan.Zero when ready to send now</returns>
        TimeSpan GetChatThrottleRemaining();

        /// <summary>
        /// Checks if a command (including aliases) is registered.
        /// </summary>
        /// <param name="command">The command string (can include arguments).</param>
        /// <returns>True if the command exists, false otherwise.</returns>
        bool IsValidCommand(string command);

        /// <summary>
        /// Checks if a command (including aliases) can deliver its result asynchronously:
        /// the immediate response of PerformInternalCommand may be only an acknowledgement
        /// and the real result follows later through the client logger.
        /// </summary>
        /// <param name="command">The command string (can include arguments).</param>
        /// <returns>True if the command defers its result, false otherwise (also false for unknown commands).</returns>
        bool IsCommandAsync(string command);

        /// <summary>
        /// Perform an internal RCC command (not a server command, use SendText() instead for that!)
        /// </summary>
        /// <param name="command">The command</param>
        /// <param name="responseMsg">May contain a confirmation or error message after processing the command, or "" otherwise.</param>
        /// <param name="localVars">Local variables passed along with the command</param>
        /// <returns>True if the command was executed</returns>
        bool PerformInternalCommand(string command, out string responseMsg, Dictionary<string, object> localVars = null);

        /// <summary>
        /// Register a command in command prompt. Command will be automatically unregistered when unloading the Plugin.
        /// </summary>
        /// <param name="cmdName">Name of the command</param>
        /// <param name="cmdDesc">Description/usage of the command</param>
        /// <param name="cmdUsage">Usage example</param>
        /// <param name="callback">Method for handling the command</param>
        /// <returns>True if successfully registered</returns>
        bool RegisterCommand(string cmdName, string cmdDesc, string cmdUsage, CommandRunner callback);

        /// <summary>
        /// Register a command in command prompt with an explicit category. Command will be automatically unregistered when unloading the Plugin.
        /// </summary>
        /// <param name="cmdName">Name of the command</param>
        /// <param name="cmdDesc">Description/usage of the command</param>
        /// <param name="cmdUsage">Usage example</param>
        /// <param name="category">Category of the command</param>
        /// <param name="callback">Method for handling the command</param>
        /// <returns>True if successfully registered</returns>
        bool RegisterCommand(string cmdName, string cmdDesc, string cmdUsage, CommandCategory category, CommandRunner callback);

        /// <summary>
        /// Returns a formatted string listing all available commands with their arguments and descriptions
        /// </summary>
        /// <returns>Formatted string with command information</returns>
        string ListAllCommands();

        /// <summary>
        /// Structured snapshot of all registered internal commands (primary names only,
        /// aliases listed inside each entry, entries sorted by name).
        /// Main-thread getter; from worker threads call via InvokeOnMainThread.
        /// </summary>
        /// <returns>one CommandInfo per registered primary command, never null</returns>
        IReadOnlyList<CommandInfo> GetCommandCatalogue();

        /// <summary>
        /// CommandBase runner definition.
        /// Returned string will be the output of the command
        /// </summary>
        /// <param name="command">Full command</param>
        /// <param name="args">Arguments in the command</param>
        /// <returns>CommandBase result to display to the user</returns>
        delegate string CommandRunner(string command, string[] args);

        /// <summary>
        /// Invoke a task on the main thread and wait for completion
        /// </summary>
        /// <param name="task">Task to run without return value</param>
        /// <example>InvokeOnMainThread(methodThatReturnsNothing);</example>
        /// <example>InvokeOnMainThread(() => methodThatReturnsNothing(argument));</example>
        /// <example>InvokeOnMainThread(() => { yourCode(); });</example>
        void InvokeOnMainThread(Action task);

        /// <summary>
        /// Invoke a task on the main thread, wait for completion and retrieve return value.
        /// </summary>
        /// <param name="task">Task to run with any type or return value</param>
        /// <returns>Any result returned from task, result type is inferred from the task</returns>
        /// <example>bool result = InvokeOnMainThread(methodThatReturnsAbool);</example>
        /// <example>bool result = InvokeOnMainThread(() => methodThatReturnsAbool(argument));</example>
        /// <example>int result = InvokeOnMainThread(() => { yourCode(); return 42; });</example>
        /// <typeparam name="T">Type of the return value</typeparam>
        T InvokeOnMainThread<T>(Func<T> task);

        /// <summary>
        /// Send a chat message or command to the server (Enqueues messages)
        /// </summary>
        /// <param name="text">Text to send to the server</param>
        void SendText(string text);

        /// <summary>
        /// Forwards a plugin's log output to all listeners.
        /// </summary>
        /// <param name="pluginName">Name of the plugin that produced the message</param>
        /// <param name="level">Log level: debug, info, warn or error</param>
        /// <param name="message">The log message, without plugin prefix</param>
        void OnPluginLog(string pluginName, string level, string message);
    }
}
