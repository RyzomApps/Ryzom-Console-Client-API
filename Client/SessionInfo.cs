///////////////////////////////////////////////////////////////////
// This file contains modified code from 'Ryzom - MMORPG Framework'
// http://dev.ryzom.com/projects/ryzom/
// which is released under GNU Affero General Public License.
// http://www.gnu.org/licenses/
// Copyright 2010 Winch Gate Property Limited
///////////////////////////////////////////////////////////////////

using System.Collections.Generic;

namespace API.Client
{
    /// <summary>
    /// Read-only view of one character entry from the server's USER_CHARS list.
    /// </summary>
    public class CharacterInfo
    {
        /// <summary>Display name with the shard suffix removed (e.g. "Sami").</summary>
        public string Name { get; init; }

        /// <summary>Index into the character list (the number used by SelectCharacter).</summary>
        public int Slot { get; init; }

        /// <summary>Race/person index (PeopleType value).</summary>
        public int People { get; init; }

        /// <summary>Home shard index of the character; index into SessionInfo.ShardNames.</summary>
        public int ShardIndex { get; init; }

        /// <summary>Home shard name, empty while the shard names have not arrived yet.</summary>
        public string ShardName { get; init; }
    }

    /// <summary>
    /// Read-only snapshot of who this client instance is logged in as, on which shard,
    /// and which characters the server offered. Fields that depend on server data are
    /// empty/null until that data arrives (USER_CHARS): consumers must tolerate that.
    /// Obtain via IClient.GetSessionInfo(); always current, no caching needed.
    /// </summary>
    public class SessionInfo
    {
        /// <summary>Account name the client logs in with (config Username).</summary>
        public string Account { get; init; }

        /// <summary>Application server (shard) the client connects to (config ApplicationServer).</summary>
        public string ShardServer { get; init; }

        /// <summary>Characters offered by the server; empty until USER_CHARS arrives.</summary>
        public IReadOnlyList<CharacterInfo> Characters { get; init; }

        /// <summary>Shard names sent with the character list; empty until USER_CHARS arrives.</summary>
        public IReadOnlyList<string> ShardNames { get; init; }

        /// <summary>Configured character selection; -1 = interactive prompt.</summary>
        public int SelectedSlot { get; init; }

        /// <summary>Name of the selected character; null while unknown (no list yet or slot out of range).</summary>
        public string SelectedName { get; init; }
    }
}
