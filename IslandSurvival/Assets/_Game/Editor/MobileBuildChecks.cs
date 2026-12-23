using System;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace IslandSurvival.Editor
{
    // Read-only audit of the deterministic part of "prepare stable Android and
    // iOS builds". Unity, the Android SDK/NDK, Xcode, signing and physical
    // devices cannot run on the VPS, so — like the scene and gameplay checks —
    // this command validates the committed build configuration on the Mac and
    // keeps the runtime-only parts explicit: actually compiling and building
    // for Android and iOS, signing and installing still need the owner on the
    // Mac and on devices.
    //
    // Hard errors are reserved for configuration that would break a mobile
    // build (wrong scenes, too-low minimum SDK, non-IL2CPP backend, missing
    // ARM64, portrait orientation, iOS below 15.0 or not Device SDK). Owner
    // decisions — the real bundle identifiers, release signing, pinning the
    // Android target SDK and the iOS build number — are reported as warnings.
    public static class MobileBuildChecks
    {
        [MenuItem("Island Survival/Проверить готовность Android- и iOS-сборок")]
        public static void ValidateMobileBuilds()
        {
            CheckBuildReadinessContract();

            var errors = new StringBuilder();
            var warnings = new StringBuilder();

            // Build scenes: reuse the deterministic menu -> world contract so
            // the mobile build keeps MainMenu at index 0 and one Island 39.
            if (!MenuToWorldChecks.TryValidateMenuBuildOrder(EditorBuildSettings.scenes, out string sceneError))
            {
                errors.AppendLine(sceneError);
            }
            else if (!MenuToWorldChecks.TryResolveEnabledBuildScene(EditorBuildSettings.scenes, "Island 39",
                         out _, out sceneError))
            {
                errors.AppendLine(sceneError);
            }

            CollectApplicationIdentifier(BuildTargetGroup.Android, errors, warnings);
            CollectApplicationIdentifier(BuildTargetGroup.iOS, errors, warnings);
            CollectAndroid(errors, warnings);
            CollectIos(errors, warnings);
            CollectOrientation(errors);

            if (string.IsNullOrWhiteSpace(IOSLocalNetworkPrivacy.UsageDescription))
                errors.AppendLine("iOS: не задано описание Local Network Privacy (IOSLocalNetworkPrivacy).");
            else
                warnings.AppendLine("iOS: NSLocalNetworkUsageDescription добавляется post-build (IOSLocalNetworkPrivacy).");

            string report = BuildReport(errors, warnings);
            if (errors.Length > 0)
            {
                Debug.LogError("Mobile build readiness:\n" + report);
                EditorUtility.DisplayDialog("Проверка готовности сборок не пройдена", report, "ОК");
                return;
            }

            Debug.Log("Mobile build readiness (read-only):\n" + report);
            EditorUtility.DisplayDialog("Проверка готовности Android- и iOS-сборок",
                "Детерминированная конфигурация Android и iOS корректна." +
                (warnings.Length > 0 ? " Есть замечания и действия владельца — см. Console." : "") +
                " Фактические сборки, подписание и установка выполняются владельцем на Mac и устройствах.",
                "ОК");
        }

        internal static bool IsPlaceholderApplicationId(string identifier)
        {
            if (string.IsNullOrWhiteSpace(identifier)) return true;
            string value = identifier.Trim().ToLowerInvariant();
            return value.Contains("unitytechnologies")
                || value.Contains("unity-technologies")
                || value.Contains("unity3d")
                || value.Contains("unity.template")
                || value.Contains("template")
                || value.Contains("urp")
                || value.Contains("defaultcompany")
                || value.StartsWith("com.example", StringComparison.Ordinal);
        }

        internal static bool TryValidateVersionCode(int versionCode, out string error)
        {
            error = null;
            if (versionCode < 1)
            {
                error = "Android bundleVersionCode должен быть >= 1.";
                return false;
            }
            return true;
        }

        internal static bool TryValidateMinSdk(int minSdk, out string error)
        {
            error = null;
            if (minSdk < 25)
            {
                error = "Android minSdkVersion должен быть >= 25 (Android 7.1).";
                return false;
            }
            return true;
        }

        internal static bool IsArm64(int architectures)
        {
            const int arm64 = 2; // AndroidArchitecture.ARM64
            return (architectures & arm64) == arm64;
        }

        internal static bool IsLandscapeOnly(bool portrait, bool portraitUpsideDown,
            bool landscapeLeft, bool landscapeRight)
        {
            return !portrait && !portraitUpsideDown && (landscapeLeft || landscapeRight);
        }

        internal static bool TryValidateTargetOs(string version, out string error)
        {
            error = null;
            if (!Version.TryParse(version, out Version parsed))
            {
                error = "Неверная целевая версия ОС: " + version + ".";
                return false;
            }
            if (parsed < new Version(15, 0))
            {
                error = "Целевая версия ОС должна быть >= 15.0: " + version + ".";
                return false;
            }
            return true;
        }

        internal static bool TryValidateBuildNumber(string buildNumber, out string error)
        {
            error = null;
            if (string.IsNullOrWhiteSpace(buildNumber) || buildNumber.Trim() == "0")
            {
                error = "Номер сборки iOS должен быть задан (>= 1).";
                return false;
            }
            return true;
        }

        private static void CollectApplicationIdentifier(BuildTargetGroup group, StringBuilder errors,
            StringBuilder warnings)
        {
            string identifier = PlayerSettings.GetApplicationIdentifier(group);
            string label = group == BuildTargetGroup.iOS ? "iOS" : "Android";
            if (string.IsNullOrWhiteSpace(identifier))
            {
                errors.AppendLine(label + ": идентификатор приложения пуст.");
            }
            else if (IsPlaceholderApplicationId(identifier))
            {
                warnings.AppendLine(label + ": идентификатор приложения шаблонный (" + identifier +
                                    ") — задайте реальный обратный DNS-идентификатор до публикации.");
            }
        }

        private static void CollectAndroid(StringBuilder errors, StringBuilder warnings)
        {
            if (!TryValidateVersionCode(PlayerSettings.Android.bundleVersionCode, out string versionError))
                errors.AppendLine("Android: " + versionError);
            if (!TryValidateMinSdk((int)PlayerSettings.Android.minSdkVersion, out string minError))
                errors.AppendLine("Android: " + minError);
            if ((int)PlayerSettings.Android.targetSdkVersion == 0)
                warnings.AppendLine("Android: targetSdkVersion не закреплён (Auto) — закрепите актуальный уровень API для публикации.");
            if (PlayerSettings.GetScriptingBackend(BuildTargetGroup.Android) != ScriptingImplementation.IL2CPP)
                errors.AppendLine("Android: скриптовый backend должен быть IL2CPP.");
            if (!IsArm64((int)PlayerSettings.Android.targetArchitectures))
                errors.AppendLine("Android: целевая архитектура должна включать ARM64.");
            if (!PlayerSettings.Android.useCustomKeystore || string.IsNullOrWhiteSpace(PlayerSettings.Android.keystoreName))
                warnings.AppendLine("Android: релизная подпись (keystore) не настроена — действие владельца перед публикацией.");
        }

        private static void CollectIos(StringBuilder errors, StringBuilder warnings)
        {
            if (!TryValidateTargetOs(PlayerSettings.iOS.targetOSVersionString, out string osError))
                errors.AppendLine("iOS: " + osError);
            if (PlayerSettings.iOS.sdkVersion != iOSSdkVersion.DeviceSDK)
                errors.AppendLine("iOS: SDK должен быть Device SDK.");
            if (!TryValidateBuildNumber(PlayerSettings.iOS.buildNumber, out string buildError))
                warnings.AppendLine("iOS: " + buildError + " (действие владельца)");
            if (string.IsNullOrWhiteSpace(PlayerSettings.iOS.appleDeveloperTeamID) &&
                !PlayerSettings.iOS.appleEnableAutomaticSigning)
                warnings.AppendLine("iOS: подпись (Apple Developer Team / профиль) не настроена — действие владельца перед публикацией.");
        }

        private static void CollectOrientation(StringBuilder errors)
        {
            if (!IsLandscapeOnly(PlayerSettings.allowedAutorotateToPortrait,
                    PlayerSettings.allowedAutorotateToPortraitUpsideDown,
                    PlayerSettings.allowedAutorotateToLandscapeLeft,
                    PlayerSettings.allowedAutorotateToLandscapeRight))
                errors.AppendLine("Ориентация: ожидается только альбомная (книжная выключена).");
        }

        private static string BuildReport(StringBuilder errors, StringBuilder warnings)
        {
            var report = new StringBuilder();
            report.AppendLine("Ошибки: " + CountLines(errors) + ", замечания/действия владельца: " +
                              CountLines(warnings) + ".");
            if (errors.Length > 0) report.AppendLine(errors.ToString().TrimEnd());
            if (warnings.Length > 0) report.AppendLine(warnings.ToString().TrimEnd());
            return report.ToString().TrimEnd();
        }

        private static int CountLines(StringBuilder builder)
        {
            if (builder.Length == 0) return 0;
            int count = 1;
            for (int i = 0; i < builder.Length; i++)
                if (builder[i] == '\n') count++;
            return builder[builder.Length - 1] == '\n' ? count - 1 : count;
        }

        internal static void CheckBuildReadinessContract()
        {
            if (!IsPlaceholderApplicationId("com.UnityTechnologies.com.unity.template.urpblank") ||
                !IsPlaceholderApplicationId("com.Unity-Technologies.com.unity.template.urp-blank") ||
                !IsPlaceholderApplicationId("com.example.game") ||
                !IsPlaceholderApplicationId(null) ||
                !IsPlaceholderApplicationId("   "))
                throw new InvalidOperationException("Шаблонные идентификаторы приложения должны распознаваться");

            if (IsPlaceholderApplicationId("com.noval000.survival") ||
                IsPlaceholderApplicationId("com.nowikov3101.islandsurvival"))
                throw new InvalidOperationException("Реальные обратные DNS-идентификаторы не должны считаться шаблонными");

            if (!TryValidateVersionCode(1, out _) || TryValidateVersionCode(0, out _))
                throw new InvalidOperationException("Проверка Android bundleVersionCode");

            if (!TryValidateMinSdk(25, out _) || TryValidateMinSdk(24, out string minError) ||
                string.IsNullOrEmpty(minError))
                throw new InvalidOperationException("Проверка Android minSdkVersion");

            if (!IsArm64(2) || IsArm64(1) || IsArm64(0))
                throw new InvalidOperationException("Проверка архитектуры ARM64");

            if (!IsLandscapeOnly(false, false, true, true) ||
                !IsLandscapeOnly(false, false, true, false) ||
                IsLandscapeOnly(true, false, true, true) ||
                IsLandscapeOnly(false, true, true, true))
                throw new InvalidOperationException("Проверка альбомной ориентации");

            if (!TryValidateTargetOs("15.0", out _) || !TryValidateTargetOs("16.1", out _) ||
                TryValidateTargetOs("14.0", out string osError) || string.IsNullOrEmpty(osError) ||
                TryValidateTargetOs("abc", out _))
                throw new InvalidOperationException("Проверка целевой версии iOS");

            if (!TryValidateBuildNumber("1", out _) || TryValidateBuildNumber("0", out _) ||
                TryValidateBuildNumber("", out _) || TryValidateBuildNumber("  ", out _))
                throw new InvalidOperationException("Проверка номера сборки iOS");
        }
    }
}
