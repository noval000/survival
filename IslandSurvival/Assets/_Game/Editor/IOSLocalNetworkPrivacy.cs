using System.IO;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;

namespace IslandSurvival.Editor
{
    public static class IOSLocalNetworkPrivacy
    {
        internal const string UsageDescription =
            "Игра подключается к игровому серверу и синхронизирует общий остров по локальной сети.";

        [PostProcessBuild(900)]
        private static void AddLocalNetworkUsageDescription(BuildTarget target, string buildPath)
        {
            if (target != BuildTarget.iOS) return;

            string plistPath = Path.Combine(buildPath, "Info.plist");
            var plist = new PlistDocument();
            plist.ReadFromFile(plistPath);
            plist.root.SetString("NSLocalNetworkUsageDescription", UsageDescription);
            plist.WriteToFile(plistPath);
        }
    }
}
