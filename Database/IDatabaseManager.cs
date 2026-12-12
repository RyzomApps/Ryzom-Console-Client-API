///////////////////////////////////////////////////////////////////
// This file contains modified code from 'Ryzom - MMORPG Framework'
// http://dev.ryzom.com/projects/ryzom/
// which is released under GNU Affero General Public License.
// http://www.gnu.org/licenses/
// Copyright 2010 Winch Gate Property Limited
///////////////////////////////////////////////////////////////////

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
        /// (e.g. PLR:PROPERTY:HP, UI:SAVE:CHATLOG_STATE). A leading SERVER: segment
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
    }
}