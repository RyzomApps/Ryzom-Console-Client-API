///////////////////////////////////////////////////////////////////
// This file contains modified code from 'Ryzom - MMORPG Framework'
// http://dev.ryzom.com/projects/ryzom/
// which is released under GNU Affero General Public License.
// http://www.gnu.org/licenses/
// Copyright 2010 Winch Gate Property Limited
///////////////////////////////////////////////////////////////////

using System;
using System.Collections.Generic;

namespace API.Database
{
    public interface IDatabaseManager
    {
        /// <summary>
        /// Return the value of a property (the update flag is set to false)
        /// </summary>
        /// <param name="name">is the name of the property</param>
        /// <returns>the value of the property</returns>
        long GetProp(string name);

        /// <summary>
        /// Resets the specified bank. All leaf values are set to 0.
        /// </summary>
        /// <param name="gc">GameCycle (no idea what it is exactly, probably some time value)</param>
        /// <param name="bank">The banks we want to reset</param>
        void ResetBank(in uint gc, in uint bank);

        /// <summary>
        /// Resolve one node of the server database as a point-in-time snapshot.
        /// Paths use the native RCC syntax: ':'-separated segments, case-sensitive
        /// (e.g. USER:SKILL_POINTS, GROUP:0:HP, TARGET:BARS:HP). Bank names (PLR,
        /// GUILD, ...) are NOT path segments. A leading SERVER: segment
        /// is accepted and stripped; paths otherwise resolve against the server
        /// database root directly. Unknown paths return false; no node is ever created.
        /// Threading: main-thread read (the database is written on the client main
        /// thread); from worker threads marshal via InvokeOnMainThread.
        /// </summary>
        /// <param name="path">':'-separated node path</param>
        /// <param name="node">snapshot of the node when found</param>
        /// <returns>true when the node exists, false otherwise</returns>
        bool TryGetNode(string path, out DbNodeInfo node);

        /// <summary>
        /// Direct child names of a branch node, in stored (sorted) order. Returns
        /// single path segments, not full paths. Paging: start at offset 0 with
        /// max = -1 for everything; max &gt; 0 returns at most max names, advance
        /// offset until fewer than max names come back. Leaf and unknown paths
        /// yield an empty list.
        /// Threading: main-thread read; from worker threads marshal via InvokeOnMainThread.
        /// </summary>
        /// <param name="path">':'-separated branch path</param>
        /// <param name="offset">index of the first child to return (default 0)</param>
        /// <param name="max">maximum number of names, -1 for unlimited (default)</param>
        /// <returns>child names, empty when none</returns>
        IReadOnlyList<string> GetNodeNames(string path, int offset = 0, int max = -1);

        /// <summary>
        /// Convenience getter: value of a leaf node.
        /// Threading: main-thread read; from worker threads marshal via InvokeOnMainThread.
        /// </summary>
        /// <param name="path">':'-separated leaf path</param>
        /// <param name="fallback">returned when the path is unknown, a branch, or has no value yet</param>
        /// <returns>the leaf value (Value64) or fallback</returns>
        long ReadLeaf(string path, long fallback = 0);

        /// <summary>
        /// Subscribe to value changes of one node of the server database, following the
        /// original client's two observer mechanisms:
        /// - leaf path: direct leaf observer, the callback fires synchronously on the change
        ///   (mid server-delta read or on a client write), like property observers;
        /// - branch path: deferred branch observer handle — changes are marked, and the
        ///   callback fires once per changed leaf in a batch at the client's flush points
        ///   (after each DB delta batch, before the tick continues), like the original
        ///   CCDBBranchObservingHandler. Leaves created after Subscribe are still observed
        ///   (handles live on the branch); only a cleared/rebuilt branch subtree needs a
        ///   re-subscribe. Unknown paths fail; same ':'-syntax and threading rules as TryGetNode.
        /// The callback receives the changed leaf's full path (':'-separated, root-relative,
        /// built from GetFullName without the SERVER root) and its new value. Callback
        /// exceptions are caught and logged by the client — they never reach the network
        /// loop — but a throwing callback only aborts its own invocation for that change.
        /// Do not block in the callback; marshal heavy work to your own thread.
        /// One registration per path; re-subscribing the same path fails until Unsubscribe.
        /// Subscriptions are dropped on plugin unload only via explicit Unsubscribe —
        /// unsubscribe in your plugin's disable/cleanup.
        /// </summary>
        /// <param name="path">':'-separated node path (leaf or branch)</param>
        /// <param name="onChange">callback(fullLeafPath, newValue), main thread</param>
        /// <returns>true when registered, false when the path is unknown or already subscribed</returns>
        bool Subscribe(string path, Action<string, long> onChange);

        /// <summary>
        /// Subscribe to value changes of every leaf under one branch of the server database,
        /// optionally restricted to leaves whose own name is in <paramref name="leafNames"/>
        /// (the original client's positiveLeafNameFilter — e.g. watch all of 'MISSIONS' but only
        /// its TITLE/FINISHED/NPC_ALIAS leaves). Deferred branch observer: changed leaves are
        /// reported once per leaf at the client's flush points, like the branch form of
        /// Subscribe(path, ...).
        /// The callback receives the changed leaf's full path and its new value.
        /// The key is (path + leafNames): re-subscribing the same combination fails until
        /// Unsubscribe(path, leafNames). Unknown branch paths fail.
        /// </summary>
        /// <param name="path">':'-separated branch path</param>
        /// <param name="leafNames">leaf-name filter (single segments), or null for every leaf under the branch</param>
        /// <param name="onChange">callback(fullLeafPath, newValue), main thread</param>
        /// <returns>true when registered, false when the path is unknown or already subscribed</returns>
        bool Subscribe(string path, IReadOnlyList<string> leafNames, Action<string, long> onChange);

        /// <summary>
        /// Remove a subscription registered by Subscribe. Best effort on the node side:
        /// observers are removed from nodes that still exist at unsubscribe time.
        /// </summary>
        /// <param name="path">the exact path passed to Subscribe</param>
        /// <returns>true when a subscription was removed, false when none existed</returns>
        bool Unsubscribe(string path);

        /// <summary>
        /// Remove a branch subscription registered by Subscribe(path, leafNames, onChange).
        /// </summary>
        /// <param name="path">the exact path passed to Subscribe</param>
        /// <param name="leafNames">the exact leaf-name filter passed to Subscribe (null matches null)</param>
        /// <returns>true when a subscription was removed, false when none existed</returns>
        bool Unsubscribe(string path, IReadOnlyList<string> leafNames);
    }
}