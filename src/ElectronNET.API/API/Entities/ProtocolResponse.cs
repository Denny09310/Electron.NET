using System.Collections.Generic;

namespace ElectronNET.API.Entities
{
    /// <summary>Response returned by a custom Electron protocol handler.</summary>
    public class ProtocolResponse
    {
        public int StatusCode { get; set; } = 200;
        public string StatusText { get; set; }
        public Dictionary<string, string> Headers { get; set; }
        public string Body { get; set; }

        /// <summary>Binary response body encoded as Base64. Takes precedence over Body.</summary>
        public string BodyBase64 { get; set; }
    }
}
