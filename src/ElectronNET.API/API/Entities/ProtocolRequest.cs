using System.Collections.Generic;

namespace ElectronNET.API.Entities
{
    /// <summary>Metadata for a request handled by a custom Electron protocol.</summary>
    public class ProtocolRequest
    {
        public string Url { get; set; }
        public string Method { get; set; }
        public Dictionary<string, string> Headers { get; set; }

        /// <summary>Request body encoded as Base64, if the request has a body.</summary>
        public string BodyBase64 { get; set; }
    }
}
