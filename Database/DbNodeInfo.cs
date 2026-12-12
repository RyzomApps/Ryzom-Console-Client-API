///////////////////////////////////////////////////////////////////
// This file contains modified code from 'Ryzom - MMORPG Framework'
// http://dev.ryzom.com/projects/ryzom/
// which is released under GNU Affero General Public License.
// http://www.gnu.org/licenses/
// Copyright 2010 Winch Gate Property Limited
///////////////////////////////////////////////////////////////////

namespace API.Database
{
    /// <summary>
    /// Kind of a database node in a DbNodeInfo snapshot.
    /// </summary>
    public enum DbNodeKind
    {
        /// <summary>unknown or unresolved node</summary>
        Unknown = 0,

        /// <summary>a leaf holding a numeric value</summary>
        Leaf,

        /// <summary>a branch holding child nodes</summary>
        Branch
    }

    /// <summary>
    /// Immutable point-in-time snapshot of one node of the client database
    /// (see IDatabaseManager.TryGetNode / GetNodeNames / ReadLeaf).
    /// Created by the client; plugins never construct meaningful instances.
    /// Snapshot semantics: values are copied at read time, no reference into
    /// the internal node tree escapes the API.
    /// </summary>
    public sealed class DbNodeInfo
    {
        /// <summary>canonical ':'-separated path of the node as resolved (case-sensitive)</summary>
        public string Path { get; }

        /// <summary>leaf or branch</summary>
        public DbNodeKind Kind { get; }

        /// <summary>
        /// Leaf: a value has been assigned (server delta or local write).
        /// Branch: the branch exists. Unknown nodes are never returned as snapshots.
        /// </summary>
        public bool HasValue { get; }

        /// <summary>leaf value, mirror of the internal GetValue64</summary>
        public long Value64 { get; }

        /// <summary>leaf value truncated to 32 bits, mirror of the internal GetValue32</summary>
        public int Value32 { get; }

        /// <summary>leaf value truncated to 16 bits, mirror of the internal GetValue16</summary>
        public short Value16 { get; }

        /// <summary>leaf value truncated to 8 bits, mirror of the internal GetValue8</summary>
        public byte Value8 { get; }

        /// <summary>leaf value as boolean (Value64 != 0), mirror of the internal GetValueBool</summary>
        public bool ValueBool { get; }

        /// <summary>branch: number of direct children; leaf and unknown: 0</summary>
        public int ChildCount { get; }

        /// <summary>
        /// Construct a leaf snapshot. Truncations follow the internal leaf getters.
        /// </summary>
        public DbNodeInfo(string path, long value, bool hasValue, int childCount = 0)
        {
            Path = path;
            Kind = DbNodeKind.Leaf;
            HasValue = hasValue;
            Value64 = value;
            Value32 = unchecked((int)value);
            Value16 = unchecked((short)value);
            Value8 = unchecked((byte)value);
            ValueBool = value != 0;
            ChildCount = childCount;
        }

        /// <summary>
        /// Construct a branch snapshot.
        /// </summary>
        public DbNodeInfo(string path, int childCount)
        {
            Path = path;
            Kind = DbNodeKind.Branch;
            HasValue = true;
            Value64 = 0;
            Value32 = 0;
            Value16 = 0;
            Value8 = 0;
            ValueBool = false;
            ChildCount = childCount;
        }
    }
}
