using System;
using UnityEngine.Networking;

namespace IslandSurvival.UI
{
    public static class LocalSession
    {
        public static string Url {get;private set;}
        public static string PlayerId {get;private set;}
        public static string Token {get;private set;}
        public static bool Active => !string.IsNullOrEmpty(Token);
        public static void Set(string url,string player,string token){Url=url;PlayerId=player;Token=token;}
        public static void Clear(){Url=PlayerId=Token=null;}

        public static void PreventRedirects(UnityWebRequest request)
        {
            TrustApiRequest(request);
        }

        public static void TrustApiRequest(UnityWebRequest request)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            request.redirectLimit = 0;
            if (Uri.TryCreate(request.url, UriKind.Absolute, out var uri) &&
                uri.Scheme == Uri.UriSchemeHttps &&
                string.Equals(uri.IdnHost.TrimEnd('.'), IslandSurvival.Player.NetworkTransportSecurity.ServerCommonName,
                    StringComparison.OrdinalIgnoreCase))
                request.certificateHandler = IslandSurvival.Player.NetworkTransportSecurity.CreateApiCertificateHandler(request.url);
        }
    }
}
