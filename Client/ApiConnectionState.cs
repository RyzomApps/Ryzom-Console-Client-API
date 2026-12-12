///////////////////////////////////////////////////////////////////
// This file contains modified code from 'Ryzom - MMORPG Framework'
// http://dev.ryzom.com/projects/ryzom/
// which is released under GNU Affero General Public License.
// http://www.gnu.org/licenses/
// Copyright 2010 Winch Gate Property Limited
///////////////////////////////////////////////////////////////////

namespace API.Client
{
    /// <summary>
    /// API-level mirror of the client connection state machine
    /// (Client.Network.ConnectionState). Values map 1:1; the API never exposes the
    /// client-internal enum.
    /// </summary>
    public enum ApiConnectionState
    {
        /// <summary>nothing happened yet</summary>
        NotInitialized = 0,

        /// <summary>init() called</summary>
        NotConnected,

        /// <summary>connect() called, identified by the login server</summary>
        Authenticate,

        /// <summary>connecting to the frontend, sending identification</summary>
        Login,

        /// <summary>connection accepted by the frontend, synchronizing</summary>
        Synchronize,

        /// <summary>synchronized, connected, ready to work</summary>
        Connected,

        /// <summary>connection lost by frontend, probing for response</summary>
        Probe,

        /// <summary>server is stalled</summary>
        Stalled,

        /// <summary>disconnect() called, or timeout, or connection closed by frontend</summary>
        Disconnect,

        /// <summary>quit() called</summary>
        Quit
    }
}
