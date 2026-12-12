///////////////////////////////////////////////////////////////////
// This file contains modified code from 'Ryzom - MMORPG Framework'
// http://dev.ryzom.com/projects/ryzom/
// which is released under GNU Affero General Public License.
// http://www.gnu.org/licenses/
// Copyright 2010 Winch Gate Property Limited
///////////////////////////////////////////////////////////////////

using System.Collections.Generic;

namespace API.Commands
{
    /// <summary>
    /// Immutable snapshot of one registered internal command.
    /// Produced by IClient.GetCommandCatalogue(); never a live CommandBase instance.
    /// </summary>
    /// <param name="Name">Primary command name, lowercase (alias entries are not listed).</param>
    /// <param name="Aliases">Alias names of the command, may be empty.</param>
    /// <param name="Usage">Usage example string of the command.</param>
    /// <param name="Description">Translated command description, may be empty.</param>
    /// <param name="Category">Command category.</param>
    /// <param name="IsAsync">True when the command defers its real result to the logger.</param>
    public sealed record CommandInfo(
        string Name,
        IReadOnlyList<string> Aliases,
        string Usage,
        string Description,
        CommandCategory Category,
        bool IsAsync);
}
