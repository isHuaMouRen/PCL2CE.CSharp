using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Management;
using System.Net;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.VisualBasic;
using Microsoft.VisualBasic.CompilerServices;
using Newtonsoft.Json.Linq;

namespace PCL
{

    internal static class ModSecret
    {

        #region 杂项

        /* TODO ERROR: Skipped IfDirectiveTrivia
        #If DEBUG Then
        */
        public const string RegFolder = "PCLCEDebug"; // 社区开发版的注册表与社区常规版的注册表隔离，以防数据冲突
        /* TODO ERROR: Skipped ElseDirectiveTrivia
        #Else
        *//* TODO ERROR: Skipped DisabledTextTrivia
            Public Const RegFolder As String = "PCLCE" 'PCL 社区版的注册表与 PCL 的注册表隔离，以防数据冲突
        *//* TODO ERROR: Skipped EndIfDirectiveTrivia
        #End If
        */    // 用于微软登录的 ClientId
        public readonly static string OAuthClientId = EnvironmentInterop.GetSecret("MS_CLIENT_ID", readEnvDebugOnly: true).ReplaceNullOrEmpty();
        // CurseForge API Key
        public readonly static string CurseForgeAPIKey = EnvironmentInterop.GetSecret("CURSEFORGE_API_KEY", readEnvDebugOnly: true).ReplaceNullOrEmpty();
        // 遥测鉴权密钥
        public readonly static string TelemetryKey = EnvironmentInterop.GetSecret("TELEMETRY_KEY", readEnvDebugOnly: true).ReplaceNullOrEmpty();
        // Natayark ID Client Id
        public readonly static string NatayarkClientId = EnvironmentInterop.GetSecret("NAID_CLIENT_ID", readEnvDebugOnly: true).ReplaceNullOrEmpty();
        // Natayark ID Client Secret，需要经过 PASSWORD HASH 处理（https://uutool.cn/php-password/）
        public readonly static string NatayarkClientSecret = EnvironmentInterop.GetSecret("NAID_CLIENT_SECRET", readEnvDebugOnly: true).ReplaceNullOrEmpty();
        // 联机服务根地址
        public readonly static string[] LinkServers = EnvironmentInterop.GetSecret("LINK_SERVER_ROOT", readEnvDebugOnly: true).ReplaceNullOrEmpty().Split("|");

        internal static void SecretOnApplicationStart()
        {
            // 提升 UI 线程优先级
            Thread.CurrentThread.Priority = ThreadPriority.Highest;
            // 确保 .NET Framework 版本
            try
            {
                var VersionTest = new FormattedText("", System.Globalization.CultureInfo.CurrentCulture, FlowDirection.LeftToRight, Fonts.SystemTypefaces.First(), 96d, new ModBase.MyColor(), ModBase.DPI);
            }
            catch (UriFormatException ex) // 修复 #3555
            {
                Environment.SetEnvironmentVariable("windir", Environment.GetEnvironmentVariable("SystemRoot"), EnvironmentVariableTarget.User);
                var VersionTest = new FormattedText("", System.Globalization.CultureInfo.CurrentCulture, FlowDirection.LeftToRight, Fonts.SystemTypefaces.First(), 96d, new ModBase.MyColor(), ModBase.DPI);
            }
            // 检测当前文件夹权限
            var dataPath = FileService.DataPath;
            try
            {
                Directory.CreateDirectory(dataPath);
            }
            catch (Exception ex)
            {
                Interaction.MsgBox($"PCL 无法创建 PCL 文件夹（{dataPath}），请尝试：" + Constants.vbCrLf + "1. 将 PCL 移动到其他文件夹" + (ModBase.ExePath.StartsWithF("C:", true) ? "，例如 C 盘和桌面以外的其他位置。" : "。") + Constants.vbCrLf + "2. 删除当前目录中的 PCL 文件夹，然后再试。" + Constants.vbCrLf + "3. 右键 PCL 选择属性，打开 兼容性 中的 以管理员身份运行此程序。", MsgBoxStyle.Critical, "运行环境错误");
                Environment.Exit((int)ModBase.ProcessReturnValues.Cancel);
            }
            if (!ModBase.CheckPermission(ModBase.ExePath + "PCL"))
            {
                Interaction.MsgBox("PCL 没有对当前文件夹的写入权限，请尝试：" + Constants.vbCrLf + "1. 将 PCL 移动到其他文件夹" + (ModBase.ExePath.StartsWithF("C:", true) ? "，例如 C 盘和桌面以外的其他位置。" : "。") + Constants.vbCrLf + "2. 删除当前目录中的 PCL 文件夹，然后再试。" + Constants.vbCrLf + "3. 右键 PCL 选择属性，打开 兼容性 中的 以管理员身份运行此程序。", MsgBoxStyle.Critical, "运行环境错误");
                Environment.Exit((int)ModBase.ProcessReturnValues.Cancel);
            }
            // 社区版提示
            if (Conversions.ToBoolean(ModBase.Setup.Get("UiLauncherCEHint")))
            {
                int count = Conversions.ToInteger(ModBase.Setup.Get("UiLauncherCEHintCount"));
                if (count <= 0)
                {
                    ShowCEAnnounce();
                    count = 11;
                }
                ModBase.Setup.Set("UiLauncherCEHintCount", count - 1);
            }
        }
        /// <summary>
    /// 展示社区版提示
    /// </summary>
    /// <param name="IsUpdate">是否为更新时启动</param>
        public static void ShowCEAnnounce(bool IsUpdate = false)
        {
            ModMain.MyMsgBox($@"你正在使用来自 PCL-Community 的 PCL 社区版本，遇到问题请不要向官方仓库反馈！
PCL-Community 及其成员与龙腾猫跃无从属关系，且均不会为您的使用做担保。

如果你是意外下载的社区版，建议下载官方版 PCL 使用。

该版本与官方版本的特性区别：
- 联网通知：暂时没有，在做了在做了.jpg
- 主题切换：不会制作，这是需要赞助解锁的纪念性质的功能
- 百宝箱：部分内容更改和缺失，主线分支没有提供相关内容{(IsUpdate ? $"{Constants.vbCrLf}{Constants.vbCrLf}该提示总会在更新启动器时展示一次。" : "")}", "社区版本说明", "我知道了");
        }

        /// <summary>
    /// 获取原始的设备标识码
    /// </summary>
    /// <returns></returns>
        internal static string SecretGetRawCode()
        {
            return Identify.RawCode;
        }

        /// <summary>
    /// 获取设备的短标识码
    /// </summary>
        internal static string SecretGetUniqueAddress()
        {
            return Identify.LaunchId;
        }

        private static string _EncryptKeyCache = null;
        private readonly static object _cacheEncryptKeyLock = new object();
        /// <summary>
    /// 获取 AES 加密密钥
    /// </summary>
    /// <returns></returns>
        internal static string SecretGetEncryptKey()
        {
            lock (_cacheEncryptKeyLock)
            {
                if (_EncryptKeyCache is not null)
                    return _EncryptKeyCache;
                string rawCode = SecretGetRawCode();
                using (var SHA512 = System.Security.Cryptography.SHA512.Create())
                {
                    byte[] hash = SHA512.ComputeHash(Encoding.UTF8.GetBytes(rawCode));
                    string key = BitConverter.ToString(hash).Replace("-", "");
                    key = key.Substring(4, 32);
                    _EncryptKeyCache = key;
                    return key;
                }
            }
        }

        internal static void SecretLaunchJvmArgs(ref List<string> DataList)
        {
            string DataJvmCustom = Conversions.ToString(ModBase.Setup.Get("VersionAdvanceJvm", instance: ModMinecraft.McInstanceCurrent));
            DataList.Insert(0, Conversions.ToString(string.IsNullOrEmpty(DataJvmCustom) ? ModBase.Setup.Get("LaunchAdvanceJvm") : DataJvmCustom)); // 可变 JVM 参数
            switch (ModBase.Setup.Get("LaunchPreferredIpStack"))
            {
                case var @case when Operators.ConditionalCompareObjectEqual(@case, 0, false):
                    {
                        DataList.Add("-Djava.net.preferIPv4Stack=true");
                        DataList.Add("-Djava.net.preferIPv4Addresses=true");
                        break;
                    }
                case var case1 when Operators.ConditionalCompareObjectEqual(case1, 2, false):
                    {
                        DataList.Add("-Djava.net.preferIPv6Stack=true");
                        DataList.Add("-Djava.net.preferIPv6Addresses=true");
                        break;
                    }
            }
            ModLaunch.McLaunchLog("当前剩余内存：" + Math.Round(KernelInterop.GetAvailablePhysicalMemoryBytes() / 1024 / 1024 / 1024 * 10) / 10 + "G");
            DataList.Add("-Xmn" + Math.Floor(PCL.PageInstanceSetup.GetRam(ModMinecraft.McInstanceCurrent) * 1024d * 0.15d) + "m");
            DataList.Add("-Xmx" + Math.Floor(PCL.PageInstanceSetup.GetRam(ModMinecraft.McInstanceCurrent) * 1024d) + "m");
            if (!DataList.Any(d => d.Contains("-Dlog4j2.formatMsgNoLookups=true")))
                DataList.Add("-Dlog4j2.formatMsgNoLookups=true");
        }

        #endregion

        #region 网络鉴权
        internal static object SecretCdnSign(string UrlWithMark)
        {
            if (!UrlWithMark.EndsWithF("{CDN}"))
                return UrlWithMark;
            return UrlWithMark.Replace("{CDN}", "").Replace(" ", "%20");
        }
        /// <summary>
    /// 设置 Headers 的 UA、Referer。
    /// </summary>
        internal static void SecretHeadersSign(string Url, ref HttpRequestMessage Client, bool UseBrowserUserAgent = false, string CustomUserAgent = "")
        {
            Client.Version = HttpVersion.Version20;
            Client.VersionPolicy = HttpVersionPolicy.RequestVersionOrLower;
            if (Url.Contains("api.curseforge.com"))
                Client.Headers.Add("x-api-key", CurseForgeAPIKey);
            string userAgent = !string.IsNullOrEmpty(CustomUserAgent) ? CustomUserAgent : UseBrowserUserAgent ? $"PCL2/{ModBase.UpstreamVersion}.{ModBase.VersionBranchCode} PCLCE/{ModBase.VersionStandardCode} Mozilla/5.0 AppleWebKit/537.36 (KHTML, like Gecko) Chrome/136.0.0.0 Safari/537.36 Edg/136.0.0.0" : $"PCL2/{ModBase.UpstreamVersion}.{ModBase.VersionBranchCode} PCLCE/{ModBase.VersionStandardCode}";
            Client.Headers.Add("User-Agent", userAgent);

            Client.Headers.Add("Referer", "http://" + ModBase.VersionCode + ".ce.open.pcl2.server/");
        }

        #endregion

        #region 字符串加解密

        internal static string SecretDecrptyOld(string SourceString)
        {
            string Key = "00000000";
            byte[] btKey = Encoding.UTF8.GetBytes(Key);
            byte[] btIV = Encoding.UTF8.GetBytes("87160295");
            using (var des = DES.Create())
            {
                using (var MS = new MemoryStream())
                {
                    byte[] inData = Convert.FromBase64String(SourceString);
                    using (var cs = new CryptoStream(MS, des.CreateDecryptor(btKey, btIV), CryptoStreamMode.Write))
                    {
                        cs.Write(inData, 0, inData.Length);
                        cs.FlushFinalBlock();
                        return Encoding.UTF8.GetString(MS.ToArray());
                    }
                }
            }
        }

        /// <summary>
    /// 加密字符串（优化版）。
    /// </summary>
        internal static string SecretEncrypt(string SourceString)
        {
            if (string.IsNullOrEmpty(SourceString))
                return "";
            if (string.IsNullOrWhiteSpace(SourceString))
                return null;
            string Key = SecretGetEncryptKey();

            using (var aes = Aes.Create())
            {
                aes.KeySize = 256;
                aes.BlockSize = 128;
                aes.Mode = CipherMode.CBC;
                aes.Padding = PaddingMode.PKCS7;

                byte[] salt = new byte[32];
                using (var rng = RandomNumberGenerator.Create())
                {
                    rng.GetBytes(salt);
                }

                using (var deriveBytes = new Rfc2898DeriveBytes(Key, salt, 1000, HashAlgorithmName.SHA1))
                {
                    aes.Key = deriveBytes.GetBytes(aes.KeySize / 8);
                    aes.GenerateIV();
                }

                using (var ms = new MemoryStream())
                {
                    ms.Write(salt, 0, salt.Length);
                    ms.Write(aes.IV, 0, aes.IV.Length);

                    using (var cs = new CryptoStream(ms, aes.CreateEncryptor(), CryptoStreamMode.Write))
                    {
                        byte[] data = Encoding.UTF8.GetBytes(SourceString);
                        cs.Write(data, 0, data.Length);
                    }

                    return Convert.ToBase64String(ms.ToArray());
                }
            }
        }

        /// <summary>
    /// 解密字符串。
    /// </summary>
        internal static string SecretDecrypt(string SourceString)
        {
            if (string.IsNullOrEmpty(SourceString))
                return "";
            if (string.IsNullOrWhiteSpace(SourceString))
                return null;
            string Key = SecretGetEncryptKey();
            byte[] encryptedData = Convert.FromBase64String(SourceString);

            using (var aes = Aes.Create())
            {
                aes.KeySize = 256;
                aes.BlockSize = 128;
                aes.Mode = CipherMode.CBC;
                aes.Padding = PaddingMode.PKCS7;

                byte[] salt = new byte[32];
                Array.Copy(encryptedData, 0, salt, 0, salt.Length);

                byte[] iv = new byte[(aes.BlockSize / 8)];
                Array.Copy(encryptedData, salt.Length, iv, 0, iv.Length);
                aes.IV = iv;

                if (encryptedData.Length < salt.Length + iv.Length)
                {
                    throw new ArgumentException("加密数据格式无效或已损坏");
                }

                using (var deriveBytes = new Rfc2898DeriveBytes(Key, salt, 1000, HashAlgorithmName.SHA1))
                {
                    aes.Key = deriveBytes.GetBytes(aes.KeySize / 8);
                }

                int cipherTextLength = encryptedData.Length - salt.Length - iv.Length;
                using (var ms = new MemoryStream(encryptedData, salt.Length + iv.Length, cipherTextLength))
                {
                    using (var cs = new CryptoStream(ms, aes.CreateDecryptor(), CryptoStreamMode.Read))
                    {
                        using (var sr = new StreamReader(cs, Encoding.UTF8))
                        {
                            return sr.ReadToEnd();
                        }
                    }
                }
            }
        }

        #endregion

        #region 主题

        /* TODO ERROR: Skipped IfDirectiveTrivia
        #If DEBUG Then
        */
        public readonly static bool EnableCustomTheme = Environment.GetEnvironmentVariable("PCL_CUSTOM_THEME") is not null;
        private readonly static object EnvThemeHue = Environment.GetEnvironmentVariable("PCL_THEME_HUE"); // 0 ~ 359
        private readonly static object EnvThemeSat = Environment.GetEnvironmentVariable("PCL_THEME_SAT"); // 0 ~ 100
        private readonly static object EnvThemeLight = Environment.GetEnvironmentVariable("PCL_THEME_LIGHT"); // -20 ~ 20
        private readonly static object EnvThemeHueDelta = Environment.GetEnvironmentVariable("PCL_THEME_HUE_DELTA"); // -90 ~ 90
        private readonly static object CustomThemeHue = EnvThemeHue is null ? default(int?) : int.Parse(EnvThemeHue);
        private readonly static object CustomThemeSat = EnvThemeSat is null ? default(int?) : int.Parse(EnvThemeSat);
        private readonly static object CustomThemeLight = EnvThemeLight is null ? default(int?) : int.Parse(EnvThemeLight);
        private readonly static object CustomThemeHueDelta = EnvThemeHueDelta is null ? default(int?) : int.Parse(EnvThemeHueDelta);
        /* TODO ERROR: Skipped EndIfDirectiveTrivia
        #End If
        */
        public static bool IsDarkMode = false;

        public static ModBase.MyColor ColorGray1
        {
            get
            {
                return (StaticColors?.Gray1) ?? LightStaticColors.Gray1;
            }
        }

        public static ModBase.MyColor ColorGray4
        {
            get
            {
                return (StaticColors?.Gray4) ?? LightStaticColors.Gray4;
            }
        }

        public static ModBase.MyColor ColorGray5
        {
            get
            {
                return (StaticColors?.Gray5) ?? LightStaticColors.Gray5;
            }
        }

        public static ModBase.MyColor ColorSemiTransparent
        {
            get
            {
                return DynamicColors.SemiTransparent;
            }
        }

        private static ModBase.MyColor NewColor
        {
            get
            {
                return new ModBase.MyColor();
            }
        }

        public class ThemeStyleStaticColors
        {
            public readonly Color Gray1;
            public readonly Color Gray2;
            public readonly Color Gray3;
            public readonly Color Gray4;
            public readonly Color Gray5;
            public readonly Color Gray6;
            public readonly Color Gray7;
            public readonly Color Gray8;
            public readonly Color White;
            public readonly Color HalfWhite;
            public readonly Color SemiWhite;
            public readonly Color Transparent;
            public readonly Color Memory;
            public readonly Color Tooltip;
            public readonly Color BackgroundTransparentSidebar;
            public readonly Color RedBack;

            public readonly SolidColorBrush Gray1Brush;
            public readonly SolidColorBrush Gray2Brush;
            public readonly SolidColorBrush Gray3Brush;
            public readonly SolidColorBrush Gray4Brush;
            public readonly SolidColorBrush Gray5Brush;
            public readonly SolidColorBrush Gray6Brush;
            public readonly SolidColorBrush Gray7Brush;
            public readonly SolidColorBrush Gray8Brush;
            public readonly SolidColorBrush WhiteBrush;
            public readonly SolidColorBrush HalfWhiteBrush;
            public readonly SolidColorBrush SemiWhiteBrush;
            public readonly SolidColorBrush TransparentBrush;
            public readonly SolidColorBrush MemoryBrush;
            public readonly SolidColorBrush TooltipBrush;
            public readonly SolidColorBrush BackgroundTransparentSidebarBrush;
            public readonly SolidColorBrush RedBackBrush;

            public ThemeStyleStaticColors(GrayProfile style)
            {
                Gray1 = NewColor.FromHSL2(0, 0, style.L1);
                Gray2 = NewColor.FromHSL2(0, 0, style.L2);
                Gray3 = NewColor.FromHSL2(0, 0, style.L3);
                Gray4 = NewColor.FromHSL2(0, 0, style.L4);
                Gray5 = NewColor.FromHSL2(0, 0, style.L5);
                Gray6 = NewColor.FromHSL2(0, 0, style.L6);
                Gray7 = NewColor.FromHSL2(0, 0, style.L7);
                Gray8 = NewColor.FromHSL2(0, 0, style.L8);
                White = NewColor.FromHSL2(0, 0, style.G2);
                HalfWhite = NewColor.FromHSL2(0, 0, style.G2).Alpha(style.Ahw);
                SemiWhite = NewColor.FromHSL2(0, 0, style.G2).Alpha(style.Asw);
                Transparent = NewColor.FromHSL2(0, 0, style.L8).Alpha(style.At);
                Memory = NewColor.FromHSL2(0, 0, style.G3);
                Tooltip = NewColor.FromHSL2(0, 0, style.G2).Alpha(style.Atb);
                BackgroundTransparentSidebar = NewColor.FromHSL2(0, 0, style.G1).Alpha(style.Asb);
                RedBack = NewColor.FromHSL(0, 1, style.L7);

                Gray1Brush = new SolidColorBrush(Gray1);
                Gray2Brush = new SolidColorBrush(Gray2);
                Gray3Brush = new SolidColorBrush(Gray3);
                Gray4Brush = new SolidColorBrush(Gray4);
                Gray5Brush = new SolidColorBrush(Gray5);
                Gray6Brush = new SolidColorBrush(Gray6);
                Gray7Brush = new SolidColorBrush(Gray7);
                Gray8Brush = new SolidColorBrush(Gray8);
                WhiteBrush = new SolidColorBrush(White);
                HalfWhiteBrush = new SolidColorBrush(HalfWhite);
                SemiWhiteBrush = new SolidColorBrush(SemiWhite);
                TransparentBrush = new SolidColorBrush(Transparent);
                MemoryBrush = new SolidColorBrush(Memory);
                TooltipBrush = new SolidColorBrush(Tooltip);
                BackgroundTransparentSidebarBrush = new SolidColorBrush(BackgroundTransparentSidebar);
                RedBackBrush = new SolidColorBrush(RedBack);
            }
        }

        // 基于对数分布的亮度调整（看起来很高级，实际上对比线性分布性能稀烂）
        private const int HighestLight = 95;
        private const int LowestLight = 10;
        private const int LogLightBase = 1 - LowestLight;
        private readonly static object LogLightBaseRate = Math.Log(HighestLight + 1);
        public static int AdjustLight(int origin, int adjust, GrayProfile style = default)
        {
            if (origin < 0)
                return 0; // 保证不炸定义域（虽然不会有人传个负的亮度过来吧，应该...不会吧）
            if (adjust == 0)
                return origin; // 节省性能
            if (origin > HighestLight | origin < LowestLight)
                return origin; // 亮度阈值
            if (style is null)
                style = CurrentProfile();
            adjust = Conversions.ToInteger(adjust * adjust > 0 ? style.LaP : style.LaN); // 根据当前 style 调整 adjust 值
                                                                                         // 对数分布 -> 线性分布
            var originF = Operators.DivideObject(Math.Log(origin + LogLightBase), LogLightBaseRate); // 源 [0,1]
            double adjustF = adjust / 20.0d; // 参数 [-1,1]
            var resultF = Operators.AddObject(originF, Operators.MultiplyObject(adjustF, adjustF > 0d ? Operators.SubtractObject(1, originF) : originF)); // 线性插值
                                                                                                                                                          // 线性分布 -> 对数分布
            int result = (int)Math.Round(Math.Exp(Conversions.ToDouble(Operators.MultiplyObject(resultF, LogLightBaseRate))) - LogLightBase);
            return result;
        }

        public class ThemeStyleDynamicColors
        {
            public readonly Color Color1;
            public readonly Color Color2;
            public readonly Color Color3;
            public readonly Color Color4;
            public readonly Color Color5;
            public readonly Color Color6;
            public readonly Color Color7;
            public readonly Color Color8;
            public readonly Color ColorBg0;
            public readonly Color ColorBg1;
            public readonly Color SemiTransparent;

            public readonly SolidColorBrush Color1Brush;
            public readonly SolidColorBrush Color2Brush;
            public readonly SolidColorBrush Color3Brush;
            public readonly SolidColorBrush Color4Brush;
            public readonly SolidColorBrush Color5Brush;
            public readonly SolidColorBrush Color6Brush;
            public readonly SolidColorBrush Color7Brush;
            public readonly SolidColorBrush Color8Brush;
            public readonly SolidColorBrush ColorBg0Brush;
            public readonly SolidColorBrush ColorBg1Brush;
            public readonly SolidColorBrush SemiTransparentBrush;

            public ThemeStyleDynamicColors(GrayProfile style, int hue, int sat, int lightAdjust)
            {
                var sat0 = sat * style.Sa0;
                var sat1 = sat * style.Sa1;

                Color1 = NewColor.FromHSL2(hue, sat0 * 0.2d, style.L1);
                Color2 = NewColor.FromHSL2(hue, sat0, AdjustLight(style.L2, lightAdjust, style));
                Color3 = NewColor.FromHSL2(hue, sat0, AdjustLight(style.L3, lightAdjust, style));
                Color4 = NewColor.FromHSL2(hue, sat0, AdjustLight(style.L4, lightAdjust, style));
                Color5 = NewColor.FromHSL2(hue, sat1, AdjustLight(style.L5, lightAdjust, style));
                Color6 = NewColor.FromHSL2(hue, sat1, AdjustLight(style.L6, lightAdjust, style));
                Color7 = NewColor.FromHSL2(hue, sat1, AdjustLight(style.L7, lightAdjust, style));
                Color8 = NewColor.FromHSL2(hue, sat1, AdjustLight(style.L8, lightAdjust, style));
                ColorBg0 = NewColor.FromHSL2(hue, sat, AdjustLight(style.Lb0, lightAdjust, style));
                ColorBg1 = NewColor.FromHSL2(hue, sat, AdjustLight(style.Lb1, lightAdjust, style)).Alpha(style.Ab);
                SemiTransparent = NewColor.FromHSL2(hue, sat, AdjustLight(style.L8, lightAdjust, style)).Alpha(style.Ast);

                Color1Brush = new SolidColorBrush(Color1);
                Color2Brush = new SolidColorBrush(Color2);
                Color3Brush = new SolidColorBrush(Color3);
                Color4Brush = new SolidColorBrush(Color4);
                Color5Brush = new SolidColorBrush(Color5);
                Color6Brush = new SolidColorBrush(Color6);
                Color7Brush = new SolidColorBrush(Color7);
                Color8Brush = new SolidColorBrush(Color8);
                ColorBg0Brush = new SolidColorBrush(ColorBg0);
                ColorBg1Brush = new SolidColorBrush(ColorBg1);
                SemiTransparentBrush = new SolidColorBrush(SemiTransparent);
            }
        }

        public static GrayProfileConfig GrayProfile { get; set; } = default;

        public static ThemeStyleStaticColors LightStaticColors { get; set; } = null;

        public static ThemeStyleStaticColors DarkStaticColors { get; set; } = null;

        public static GrayProfile CurrentProfile()
        {
            return GrayProfile.CurrentProfile(IsDarkMode);
        }

        public static ThemeStyleStaticColors StaticColors { get; set; } = null;

        public static ThemeStyleDynamicColors DynamicColors { get; set; } = null;

        public static int ThemeNow = -1;
        // Public ColorHue As Integer = If(IsDarkMode, 200, 210), ColorSat As Integer = If(IsDarkMode, 100, 85), ColorLightAdjust As Integer = If(IsDarkMode, 15, 0), ColorHueTopbarDelta As Object = 0
        public static int ColorHue = 210;
        public static int ColorSat = 85;
        public static int ColorLightAdjust = 0;
        public static object ColorHueTopbarDelta = 0;
        public static int ThemeDontClick = 0;

        // 深色模式事件

        // 定义自定义事件
        public static event EventHandler<bool> ThemeChanged;

        // 触发事件的函数
        public static void RaiseThemeChanged(bool isDarkMode)
        {
            ThemeChanged?.Invoke("", isDarkMode);
        }

        public static void ThemeRefresh(int NewTheme = -1)
        {
            ThemeRefreshColor();
            RaiseThemeChanged(IsDarkMode);
            ThemeRefreshMain();
        }

        public static double GetDarkThemeLight(double OriginalLight)
        {
            if (IsDarkMode)
            {
                return OriginalLight * 0.1d;
            }
            else
            {
                return OriginalLight;
            }
        }

        private readonly static int[] HueList = new[] { 200, 210, 225 };
        private readonly static int[] SatList = new[] { 100, 85, 70 };
        private readonly static int[] LightList = new[] { 7, 0, -2 };

        public static void ThemeRefreshColor()
        {
            /* TODO ERROR: Skipped IfDirectiveTrivia
            #If DEBUG Then
            */
            if (EnableCustomTheme)
            {
                if (CustomThemeHue is not null)
                    ColorHue = Conversions.ToInteger(CustomThemeHue);
                if (CustomThemeSat is not null)
                    ColorSat = Conversions.ToInteger(CustomThemeSat);
                if (CustomThemeLight is not null)
                    ColorLightAdjust = Conversions.ToInteger(CustomThemeLight);
                if (CustomThemeHueDelta is not null)
                    ColorHueTopbarDelta = CustomThemeHueDelta;
            }
            else
            {
                /* TODO ERROR: Skipped EndIfDirectiveTrivia
                #End If
                */
                int colorIndex = Conversions.ToInteger(IsDarkMode ? ModBase.Setup.Get("UiDarkColor") : ModBase.Setup.Get("UiLightColor"));
                ColorHue = HueList[colorIndex];
                ColorSat = SatList[colorIndex];
                ColorLightAdjust = LightList[colorIndex];
                ColorHueTopbarDelta = 0;
                /* TODO ERROR: Skipped IfDirectiveTrivia
                #If DEBUG Then
                */
            }
            /* TODO ERROR: Skipped EndIfDirectiveTrivia
            #End If
            */
            if (GrayProfile is null)
            {
                AnyType result = FileService.WaitForResult(PredefinedFileItems.GrayProfile);
                if (result is null)
                {
                    ModBase.Log("[Theme] 无法获取灰阶配置", ModBase.LogLevel.Debug);
                }
                else if (result.Type.IsSubclassOf(typeof(Exception)))
                {
                    Log(result.Value<Exception>, "[Theme] 获取灰阶配置时出错", ModBase.LogLevel.Hint);
                }
                else
                {
                    GrayProfile = result.Value<GrayProfileConfig>;
                }
                if (GrayProfile is null || !GrayProfile.IsEnabled)
                {
                    ModBase.Log("[Theme] 正在使用默认灰阶配置");
                    GrayProfile = new GrayProfileConfig() { IsEnabled = true };
                }
                else
                {
                    ModBase.Log("[Theme] 生效灰阶配置: " + PredefinedFileItems.GrayProfile.TargetPath);
                }
                LightStaticColors = new ThemeStyleStaticColors(GrayProfile.Light);
                DarkStaticColors = new ThemeStyleStaticColors(GrayProfile.Dark);
            }

            var res = PCL.Application.Current.Resources;
            StaticColors = IsDarkMode ? DarkStaticColors : LightStaticColors;
            DynamicColors = new ThemeStyleDynamicColors(CurrentProfile(), ColorHue, ColorSat, ColorLightAdjust);

            res("ColorObjectGray1") = StaticColors.Gray1;
            res("ColorObjectGray2") = StaticColors.Gray2;
            res("ColorObjectGray3") = StaticColors.Gray3;
            res("ColorObjectGray4") = StaticColors.Gray4;
            res("ColorObjectGray5") = StaticColors.Gray5;
            res("ColorObjectGray6") = StaticColors.Gray6;
            res("ColorObjectGray7") = StaticColors.Gray7;
            res("ColorObjectGray8") = StaticColors.Gray8;

            res("ColorBrushGray1") = StaticColors.Gray1Brush;
            res("ColorBrushGray2") = StaticColors.Gray2Brush;
            res("ColorBrushGray3") = StaticColors.Gray3Brush;
            res("ColorBrushGray4") = StaticColors.Gray4Brush;
            res("ColorBrushGray5") = StaticColors.Gray5Brush;
            res("ColorBrushGray6") = StaticColors.Gray6Brush;
            res("ColorBrushGray7") = StaticColors.Gray7Brush;
            res("ColorBrushGray8") = StaticColors.Gray8Brush;

            res("ColorObject1") = DynamicColors.Color1;
            res("ColorObject2") = DynamicColors.Color2;
            res("ColorObject3") = DynamicColors.Color3;
            res("ColorObject4") = DynamicColors.Color4;
            res("ColorObject5") = DynamicColors.Color5;
            res("ColorObject6") = DynamicColors.Color6;
            res("ColorObject7") = DynamicColors.Color7;
            res("ColorObject8") = DynamicColors.Color8;
            res("ColorObjectBg0") = DynamicColors.ColorBg0;
            res("ColorObjectBg1") = DynamicColors.ColorBg1;

            res("ColorBrush1") = DynamicColors.Color1Brush;
            res("ColorBrush2") = DynamicColors.Color2Brush;
            res("ColorBrush3") = DynamicColors.Color3Brush;
            res("ColorBrush4") = DynamicColors.Color4Brush;
            res("ColorBrush5") = DynamicColors.Color5Brush;
            res("ColorBrush6") = DynamicColors.Color6Brush;
            res("ColorBrush7") = DynamicColors.Color7Brush;
            res("ColorBrush8") = DynamicColors.Color8Brush;
            res("ColorBrushBg0") = DynamicColors.ColorBg0Brush;
            res("ColorBrushBg1") = DynamicColors.ColorBg1Brush;

            res("ColorBrushWhite") = StaticColors.WhiteBrush;
            res("ColorBrushHalfWhite") = StaticColors.HalfWhiteBrush;
            res("ColorBrushSemiWhite") = StaticColors.SemiWhiteBrush;
            res("ColorBrushBackgroundTransparentSidebar") = StaticColors.BackgroundTransparentSidebarBrush;
            res("ColorBrushTransparent") = StaticColors.TransparentBrush;
            res("ColorBrushSemiTransparent") = DynamicColors.SemiTransparentBrush;
            res("ColorBrushToolTip") = StaticColors.TooltipBrush;
            res("ColorBrushMemory") = StaticColors.MemoryBrush;
            res("ColorBrushMsgBox") = StaticColors.WhiteBrush;
            res("ColorBrushRedBack") = StaticColors.RedBackBrush;
            res("ColorBrushMsgBoxText") = res("ColorBrush1");
        }

        public static void ThemeRefreshMain()
        {
            /* TODO ERROR: Skipped IfDirectiveTrivia
            #If DEBUG Then
            */
            if (EnableCustomTheme)
                ThemeNow = 14;
            /* TODO ERROR: Skipped EndIfDirectiveTrivia
            #End If
            */
            ModBase.RunInUi(() =>
      {
          // 顶部条背景
          if (!ModMain.FrmMain.IsLoaded)
              return;
          ;
          double lightAdjust = ColorLightAdjust * 1.2d;
          if (ThemeNow == 5)
          {
              Brush.GradientStops.Add(new GradientStop() { Offset = 0d, Color = new ModBase.MyColor().FromHSL2(ColorHue, ColorSat, 25d) });
              Brush.GradientStops.Add(new GradientStop() { Offset = 0.5d, Color = new ModBase.MyColor().FromHSL2(ColorHue, ColorSat, 15d) });
              Brush.GradientStops.Add(new GradientStop() { Offset = 1d, Color = new ModBase.MyColor().FromHSL2(ColorHue, ColorSat, 25d) });
              ModMain.FrmMain.PanTitle.Background = Brush;
              ModMain.FrmMain.PanTitle.Background.Freeze();
          }
          else if (!(ThemeNow == 12 || ThemeDontClick == 2))
          {
              if (ColorHueTopbarDelta is int)
              {
                  Brush.GradientStops.Add(new GradientStop() { Offset = 0d, Color = new ModBase.MyColor().FromHSL2(Operators.SubtractObject(ColorHue, ColorHueTopbarDelta), ColorSat, AdjustLight(48, lightAdjust)) });
                  Brush.GradientStops.Add(new GradientStop() { Offset = 0.5d, Color = new ModBase.MyColor().FromHSL2(ColorHue, ColorSat, AdjustLight(54, lightAdjust)) });
                  Brush.GradientStops.Add(new GradientStop() { Offset = 1d, Color = new ModBase.MyColor().FromHSL2(Operators.AddObject(ColorHue, ColorHueTopbarDelta), ColorSat, AdjustLight(48, lightAdjust)) });
              }
              else
              {
                  Brush.GradientStops.Add(new GradientStop() { Offset = 0d, Color = new ModBase.MyColor().FromHSL2(Operators.AddObject(ColorHue, ModSecret.ColorHueTopbarDelta(0)), ColorSat, AdjustLight(48, lightAdjust)) });
                  Brush.GradientStops.Add(new GradientStop() { Offset = 0.5d, Color = new ModBase.MyColor().FromHSL2(Operators.AddObject(ColorHue, ModSecret.ColorHueTopbarDelta(1)), ColorSat, AdjustLight(54, lightAdjust)) });
                  Brush.GradientStops.Add(new GradientStop() { Offset = 1d, Color = new ModBase.MyColor().FromHSL2(Operators.AddObject(ColorHue, ModSecret.ColorHueTopbarDelta(2)), ColorSat, AdjustLight(48, lightAdjust)) });
              }
              ModMain.FrmMain.PanTitle.Background = Brush;
              ModMain.FrmMain.PanTitle.Background.Freeze();
          }
          else
          {
              Brush.GradientStops.Add(new GradientStop() { Offset = 0d, Color = new ModBase.MyColor().FromHSL2(ColorHue - 21, ColorSat, AdjustLight(53, lightAdjust)) });
              Brush.GradientStops.Add(new GradientStop() { Offset = 0.33d, Color = new ModBase.MyColor().FromHSL2(ColorHue - 7, ColorSat, AdjustLight(47, lightAdjust)) });
              Brush.GradientStops.Add(new GradientStop() { Offset = 0.67d, Color = new ModBase.MyColor().FromHSL2(ColorHue + 7, ColorSat, AdjustLight(47, lightAdjust)) });
              Brush.GradientStops.Add(new GradientStop() { Offset = 1d, Color = new ModBase.MyColor().FromHSL2(ColorHue + 21, ColorSat, AdjustLight(53, lightAdjust)) });
              ModMain.FrmMain.PanTitle.Background = Brush;
          }
          // 主页面背景
          if (Conversions.ToBoolean(ModBase.Setup.Get("UiBackgroundColorful")))
          {
              Brush = new LinearGradientBrush() { EndPoint = new Point(0.1d, 1d), StartPoint = new Point(0.9d, 0d) };
              int hue1, hue2;
              if (ThemeNow == 14 && ColorHueTopbarDelta is int)
              {
                  hue1 = Conversions.ToInteger(Operators.AddObject(ColorHue, ColorHueTopbarDelta));
                  hue2 = Conversions.ToInteger(Operators.SubtractObject(ColorHue, ColorHueTopbarDelta));
              }
              else
              {
                  hue1 = ColorHue - 15;
                  hue2 = ColorHue + 15;
              }
              Brush.GradientStops.Add(new GradientStop() { Offset = -0.1d, Color = new ModBase.MyColor().FromHSL2(hue1, ColorSat * 0.8d, GetDarkThemeLight(80d)) });
              Brush.GradientStops.Add(new GradientStop() { Offset = 0.4d, Color = new ModBase.MyColor().FromHSL2(ColorHue, ColorSat * 0.8d, GetDarkThemeLight(90d)) });
              Brush.GradientStops.Add(new GradientStop() { Offset = 1.1d, Color = new ModBase.MyColor().FromHSL2(hue2, ColorSat * 0.8d, GetDarkThemeLight(80d)) });
              ModMain.FrmMain.PanForm.Background = Brush;
          }
          else
          {
              ModMain.FrmMain.PanForm.Background = new ModBase.MyColor(IsDarkMode ? 20 : 245, IsDarkMode ? 20 : 245, IsDarkMode ? 20 : 245);
          }
          ModMain.FrmMain.PanForm.Background.Freeze();

          // 通用ContextMenu主题刷新
          RefreshAllContextMenuThemes();
      });
        }
        internal static void ThemeCheckAll(bool EffectSetup)
        {
        }
        internal static bool ThemeCheckOne(int Id)
        {
            return true;
        }
        internal static bool ThemeUnlock(int Id, bool ShowDoubleHint = true, string UnlockHint = null)
        {
            return false;
        }
        internal static bool ThemeCheckGold(string Code = null)
        {
            return false;
        }
        internal static bool? DonateCodeInput()
        {
            return default;
        }

        #endregion

        #region 更新

        public static bool IsCheckingUpdates = false;
        public static bool IsUpdateWaitingRestart = false;
        public static UpdatesWrapperModel RemoteServer = new UpdatesWrapperModel(new[] { new UpdatesMirrorChyanModel(), new UpdatesRandomModel(new[] { new UpdatesMinioModel("https://s3.pysio.online/pcl2-ce/", "Pysio"), new UpdatesMinioModel("https://staticassets.naids.com/resources/pclce/", "Naids") }), new UpdatesMinioModel("https://github.com/PCL-Community/PCL2_CE_Server/raw/main/", "GitHub") });
        public static object IsUpdBetaChannel
        {
            get
            {
                if (ModBase.VersionBaseName.Contains("beta"))
                    return true;
                return Operators.ConditionalCompareObjectEqual(ModBase.Setup.Get("SystemSystemUpdateBranch"), 1, false);
            }
        }

        public static void UpdateCheckByButton()
        {
            if (IsCheckingUpdates)
            {
                ModMain.Hint("正在检查更新中，请稍后再试……");
                return;
            }
            ModMain.Hint("正在获取更新信息...");
            ModBase.RunInNewThread(() => { try { NoticeUserUpdate(); } catch (Exception ex) { ModBase.Log(ex, "[Update] 获取启动器更新信息失败", ModBase.LogLevel.Hint); ModMain.Hint("获取启动器更新信息失败，请检查网络连接", ModMain.HintType.Critical); } });
        }
        public static bool IsVerisonLatest()
        {
            try
            {
                return RemoteServer.IsLatest(Conversions.ToBoolean(IsUpdBetaChannel) ? UpdateChannel.beta : UpdateChannel.stable, ModBase.IsArm64System ? UpdateArch.arm64 : UpdateArch.x64, SemVer.Parse(ModBase.VersionBaseName), ModBase.VersionCode);
            }
            catch (Exception ex)
            {
                ModBase.Log(ex, "无法获取最新版本信息，请检查网络连接", ModBase.LogLevel.Hint);
                return false;
            }
        }
        public static void NoticeUserUpdate(bool Silent = false)
        {
            if (!IsVerisonLatest())
            {
                VersionDataModel latest = null;
                Exception checkUpdateEx = null;
                ModBase.RunInNewThread(() => { try { latest = RemoteServer.GetLatestVersion(Conversions.ToBoolean(IsUpdBetaChannel) ? UpdateChannel.beta : UpdateChannel.stable, ModBase.IsArm64System ? UpdateArch.arm64 : UpdateArch.x64); } catch (Exception ex) { checkUpdateEx = ex; } }).Join();
                if (latest is null)
                {
                    ModBase.Log(checkUpdateEx, "[Update] 检查更新失败", ModBase.LogLevel.Msgbox);
                    return;
                }
                if (!latest.VersionName.StartsWithF("2.12.") && !ModBase.ShellAndGetOutput("cmd", "/c dotnet --list-runtimes").ContainsF("Microsoft.WindowsDesktop.App 8.0.", true))
                {
                    ModMain.MyMsgBox($"发现了启动器更新（版本 2.13.0），但是新版本要求你的电脑安装 .NET 8 才可以运行。{Constants.vbCrLf}你需要先安装 .NET 8 才可以继续更新。{Constants.vbCrLf}{Constants.vbCrLf}点击下方按钮打开网页，然后选择 ⌈.NET 桌面运行时⌋ 中的 {(ModBase.IsArm64System ? "Arm64" : "x64")} 选项下载。", "启动器更新 - 缺少运行环境", "下载 .NET 8 运行时", "取消", Button1Action: () => ModBase.OpenWebsite($"https://get.dot.net/8"), ForceWait: true);
                    return;
                }
                if (ModMain.MyMsgBoxMarkdown($"启动器有新版本可用（{ModBase.VersionBaseName} -> {latest.VersionName}){Constants.vbCrLf}是否立即更新？{Constants.vbCrLf}{Constants.vbCrLf}{latest.Changelog}", "启动器更新", "更新", "取消") == 1)
                {
                    UpdateStart(false);
                }
            }
            else if (!Silent)
                ModMain.Hint("启动器已是最新版 " + ModBase.VersionBaseName + "，无须更新啦！", ModMain.HintType.Finish);
        }

        public static void UpdateStart(bool Slient, string ReceivedKey = null, bool ForceValidated = false)
        {
            string DlTargetPath = ModBase.ExePath + @"PCL\Plain Craft Launcher Community Edition.exe";
            ModBase.RunInNewThread(() =>
                {
                    try
                    {
                        ;
                        // 构造步骤加载器
#error Cannot convert LocalDeclarationStatementSyntax - see comment for details
                        /* Cannot convert LocalDeclarationStatementSyntax, System.NullReferenceException: 未将对象引用设置到对象的实例。
                                               在 ICSharpCode.CodeConverter.CSharp.CommonConversions.ShouldPreferExplicitType(ExpressionSyntax exp, ITypeSymbol expConvertedType, Boolean& isNothingLiteral)
                                               在 ICSharpCode.CodeConverter.CSharp.CommonConversions.<SplitVariableDeclarationsAsync>d__34.MoveNext()
                                            --- 引发异常的上一位置中堆栈跟踪的末尾 ---
                                               在 System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw()
                                               在 ICSharpCode.CodeConverter.CSharp.MethodBodyExecutableStatementVisitor.<SplitVariableDeclarationsAsync>d__61.MoveNext()
                                            --- 引发异常的上一位置中堆栈跟踪的末尾 ---
                                               在 System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw()
                                               在 ICSharpCode.CodeConverter.CSharp.MethodBodyExecutableStatementVisitor.<VisitLocalDeclarationStatement>d__31.MoveNext()
                                            --- 引发异常的上一位置中堆栈跟踪的末尾 ---
                                               在 System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw()
                                               在 ICSharpCode.CodeConverter.CSharp.PerScopeStateVisitorDecorator.<AddLocalVariablesAsync>d__6.MoveNext()
                                            --- 引发异常的上一位置中堆栈跟踪的末尾 ---
                                               在 System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw()
                                               在 ICSharpCode.CodeConverter.CSharp.CommentConvertingMethodBodyVisitor.<DefaultVisitInnerAsync>d__3.MoveNext()

                                            Input:
                                                                           Dim version = Global.PCL.ModSecret.RemoteServer.GetLatestVersion(
                                                                           If(Global.PCL.ModSecret.IsUpdBetaChannel, Global.PCL.UpdateChannel.beta, Global.PCL.UpdateChannel.stable),
                                                                           If(Global.PCL.ModBase.IsArm64System, Global.PCL.UpdateArch.arm64, Global.PCL.UpdateArch.x64))

                                             */
                        ModBase.WriteFile($"{ModBase.PathTemp}CEUpdateLog.md", version.Changelog);
                        ;
                        // 下载
#error Cannot convert LocalDeclarationStatementSyntax - see comment for details
                        /* Cannot convert LocalDeclarationStatementSyntax, System.NullReferenceException: 未将对象引用设置到对象的实例。
                                               在 ICSharpCode.CodeConverter.CSharp.CommonConversions.ShouldPreferExplicitType(ExpressionSyntax exp, ITypeSymbol expConvertedType, Boolean& isNothingLiteral)
                                               在 ICSharpCode.CodeConverter.CSharp.CommonConversions.<SplitVariableDeclarationsAsync>d__34.MoveNext()
                                            --- 引发异常的上一位置中堆栈跟踪的末尾 ---
                                               在 System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw()
                                               在 ICSharpCode.CodeConverter.CSharp.MethodBodyExecutableStatementVisitor.<SplitVariableDeclarationsAsync>d__61.MoveNext()
                                            --- 引发异常的上一位置中堆栈跟踪的末尾 ---
                                               在 System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw()
                                               在 ICSharpCode.CodeConverter.CSharp.MethodBodyExecutableStatementVisitor.<VisitLocalDeclarationStatement>d__31.MoveNext()
                                            --- 引发异常的上一位置中堆栈跟踪的末尾 ---
                                               在 System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw()
                                               在 ICSharpCode.CodeConverter.CSharp.PerScopeStateVisitorDecorator.<AddLocalVariablesAsync>d__6.MoveNext()
                                            --- 引发异常的上一位置中堆栈跟踪的末尾 ---
                                               在 System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw()
                                               在 ICSharpCode.CodeConverter.CSharp.CommentConvertingMethodBodyVisitor.<DefaultVisitInnerAsync>d__3.MoveNext()

                                            Input:
                                                                           '构造步骤加载器
                                                                           Dim Loaders As New Global.System.Collections.Generic.List(Of Global.PCL.ModLoader.LoaderBase)

                                             */
                        Loaders.AddRange((IEnumerable<ModLoader.LoaderBase>)RemoteServer.GetDownloadLoader(Conversions.ToBoolean(IsUpdBetaChannel) ? UpdateChannel.beta : UpdateChannel.stable, ModBase.IsArm64System ? UpdateArch.arm64 : UpdateArch.x64, DlTargetPath));
                        Loaders.Add(new ModLoader.LoaderTask<int, int>("校验更新", () =>
         {
                            string curHash = ModBase.GetFileSHA256(DlTargetPath);
                            if ((curHash ?? "") != (version.SHA256 ?? ""))
                            {
                                throw new Exception($"更新文件 SHA256 不正确，应该为 {version.SHA256}，实际为 {curHash}");
                            }
                        }));
                        if (!Slient)
                        {
                            Loaders.Add(new ModLoader.LoaderTask<int, int>("安装更新", () => UpdateRestart(true)));
                            // 启动
                        }

         ;
#error Cannot convert LocalDeclarationStatementSyntax - see comment for details
                        /* Cannot convert LocalDeclarationStatementSyntax, System.NullReferenceException: 未将对象引用设置到对象的实例。
                                               在 ICSharpCode.CodeConverter.CSharp.CommonConversions.ShouldPreferExplicitType(ExpressionSyntax exp, ITypeSymbol expConvertedType, Boolean& isNothingLiteral)
                                               在 ICSharpCode.CodeConverter.CSharp.CommonConversions.<SplitVariableDeclarationsAsync>d__34.MoveNext()
                                            --- 引发异常的上一位置中堆栈跟踪的末尾 ---
                                               在 System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw()
                                               在 ICSharpCode.CodeConverter.CSharp.MethodBodyExecutableStatementVisitor.<SplitVariableDeclarationsAsync>d__61.MoveNext()
                                            --- 引发异常的上一位置中堆栈跟踪的末尾 ---
                                               在 System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw()
                                               在 ICSharpCode.CodeConverter.CSharp.MethodBodyExecutableStatementVisitor.<VisitLocalDeclarationStatement>d__31.MoveNext()
                                            --- 引发异常的上一位置中堆栈跟踪的末尾 ---
                                               在 System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw()
                                               在 ICSharpCode.CodeConverter.CSharp.PerScopeStateVisitorDecorator.<AddLocalVariablesAsync>d__6.MoveNext()
                                            --- 引发异常的上一位置中堆栈跟踪的末尾 ---
                                               在 System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw()
                                               在 ICSharpCode.CodeConverter.CSharp.CommentConvertingMethodBodyVisitor.<DefaultVisitInnerAsync>d__3.MoveNext()

                                            Input:
                                                                           '启动
                                                                           Dim Loader As New Global.PCL.ModLoader.LoaderCombo(Of Global.Newtonsoft.Json.Linq.JObject)("启动器更新", Loaders)

                                             */
                        Loader.Start();
                        if (Slient)
                        {
                            IsUpdateWaitingRestart = true;
                        }
                        else
                        {
                            ModLoader.LoaderTaskbarAdd(Loader);
                            ModMain.FrmMain.BtnExtraDownload.ShowRefresh();
                            ModMain.FrmMain.BtnExtraDownload.Ribble();
                        }
                    }
                    catch (Exception ex)
                    {
                        ModBase.Log(ex, "[Update] 下载启动器更新文件失败", ModBase.LogLevel.Hint);
                        ModMain.Hint("下载启动器更新文件失败，请检查网络连接", ModMain.HintType.Critical);
                    }
                });
        }
        public static void UpdateRestart(bool TriggerRestartAndByEnd)
        {
            try
            {
                string fileName = ModBase.ExePath + @"PCL\Plain Craft Launcher Community Edition.exe";
                if (!File.Exists(fileName))
                {
                    ModBase.Log("[System] 更新失败：未找到更新文件");
                    return;
                }
                // id old new restart
                string text = $"update {Process.GetCurrentProcess().Id} \"{ModBase.ExePathWithName}\" \"{fileName}\" true";
                ModBase.Log("[System] 更新程序启动，参数：" + text, ModBase.LogLevel.Normal, "出现错误");
                Process.Start(new ProcessStartInfo(fileName) { WindowStyle = ProcessWindowStyle.Hidden, CreateNoWindow = true, Arguments = text });
                if (TriggerRestartAndByEnd)
                {
                    ModMain.FrmMain.EndProgram(false);
                    ModBase.Log("[System] 已由于更新强制结束程序", ModBase.LogLevel.Normal, "出现错误");
                }
            }
            catch (Win32Exception ex)
            {
                ModBase.Log(ex, "自动更新时触发 Win32 错误，疑似被拦截", ModBase.LogLevel.Debug, "出现错误");
                if (ModMain.MyMsgBox(string.Format(@"由于被 Windows 安全中心拦截，或者存在权限问题，导致 PCL 无法更新。{0}请将 PCL 所在文件夹加入白名单，或者手动用 {1}PCL\Plain Craft Launcher Community Edition.exe 替换当前文件！", Constants.vbCrLf, ModBase.ExePath), "更新失败", "查看帮助", "确定", "", true, true, false, null, null, null) == 1)
                {
                    ModEvent.TryStartEvent("打开帮助", "启动器/Microsoft Defender 添加排除项.json");
                }
            }
        }
        public static void UpdateReplace(int ProcessId, string OldFileName, string NewFileName, bool TriggerRestart)
        {
            try
            {
                var ps = Process.GetProcessById(ProcessId);
                if (!ps.HasExited)
                {
                    ps.Kill();
                }
            }
            catch (Exception ex)
            {
            }
            Exception ex2 = null;
            int num = 0;
            do
            {
                do
                {
                    try
                    {
                        if (File.Exists(OldFileName))
                        {
                            File.Delete(OldFileName);
                        }
                        if (!File.Exists(OldFileName))
                        {
                            break;
                        }
                    }
                    catch (Exception ex3)
                    {
                        ex2 = ex3;
                    }
                    finally
                    {
                        Thread.Sleep(500);
                    }
                }
                while (false);
                num += 1;
            }
            while (num <= 4);
            if (!File.Exists(OldFileName) && File.Exists(NewFileName))
            {
                try
                {
                    ModBase.CopyFile(NewFileName, OldFileName);
                }
                catch (UnauthorizedAccessException ex4)
                {
                    Interaction.MsgBox("PCL 更新失败：权限不足。请手动复制 PCL 文件夹下的新版本程序。" + Constants.vbCrLf + "若 PCL 位于桌面或 C 盘，你可以尝试将其挪到其他文件夹，这可能可以解决权限问题。" + Constants.vbCrLf + ex4.Message, MsgBoxStyle.Critical, "更新失败");
                }
                catch (Exception ex5)
                {
                    Interaction.MsgBox("PCL 更新失败：无法复制新文件。请手动复制 PCL 文件夹下的新版本程序。" + Constants.vbCrLf + ex5.Message, MsgBoxStyle.Critical, "更新失败");
                    return;
                }
                if (TriggerRestart)
                {
                    try
                    {
                        Process.Start(OldFileName);
                    }
                    catch (Exception ex6)
                    {
                        Interaction.MsgBox("PCL 更新失败：无法重新启动。" + Constants.vbCrLf + ex6.Message, MsgBoxStyle.Critical, "更新失败");
                    }
                }
                return;
            }
            if (ex2 is UnauthorizedAccessException)
            {
                Interaction.MsgBox(string.Concat(new string[] { "由于权限不足，PCL 无法完成更新。请尝试：" + Constants.vbCrLf, ModBase.ExePath.StartsWithF(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), false) || ModBase.ExePath.StartsWithF(Environment.GetFolderPath(Environment.SpecialFolder.Personal), false) ? " - 将 PCL 文件移动到桌面、文档以外的文件夹（这或许可以一劳永逸地解决权限问题）" + Constants.vbCrLf : "", ModBase.ExePath.StartsWithF("C", true) ? " - 将 PCL 文件移动到 C 盘以外的文件夹（这或许可以一劳永逸地解决权限问题）" + Constants.vbCrLf : "", " - 右键以管理员身份运行 PCL" + Constants.vbCrLf + " - 手动复制已下载到 PCL 文件夹下的新版本程序，覆盖原程序" + Constants.vbCrLf + Constants.vbCrLf, ex2.Message }), MsgBoxStyle.Critical, "更新失败");
                return;
            }
            Interaction.MsgBox("PCL 更新失败：无法删除原文件。请手动复制已下载到 PCL 文件夹下的新版本程序覆盖原程序。" + Constants.vbCrLf + ex2.Message, MsgBoxStyle.Critical, "更新失败");
        }
        /// <summary>
    /// 确保 PathTemp 下的 Latest.exe 是最新正式版的 PCL，它会被用于整合包打包。
    /// 如果不是，则下载一个。
    /// </summary>
        internal static void DownloadLatestPCL(ModLoader.LoaderBase LoaderToSyncProgress = null)
        {
            // 注意：如果要自行实现这个功能，请换用另一个文件路径，以免与官方版本冲突
            string LatestPCLPath = ModBase.PathTemp + "CE-Latest.exe";
            var target = RemoteServer.GetLatestVersion(UpdateChannel.stable, ModBase.IsArm64System ? UpdateArch.arm64 : UpdateArch.x64);
            if (target is null)
                throw new Exception("无法获取更新");
            if (File.Exists(LatestPCLPath) && (ModBase.GetFileSHA256(LatestPCLPath) ?? "") == (target.SHA256 ?? ""))
            {
                ModBase.Log("[System] 最新版 PCL 已存在，跳过下载");
                return;
            }
            if ((ModBase.GetFileSHA256(ModBase.ExePathWithName) ?? "") == (target.SHA256 ?? "")) // 正在使用的版本符合要求，直接拿来用
            {
                ModBase.CopyFile(ModBase.ExePathWithName, LatestPCLPath);
                return;
            }

            var loaders = RemoteServer.GetDownloadLoader(UpdateChannel.stable, ModBase.IsArm64System ? UpdateArch.arm64 : UpdateArch.x64, LatestPCLPath);
            var loader = new ModLoader.LoaderCombo<int>("下载最新稳定版", loaders);
            loader.Start();
            loader.WaitForExit();
        }

        #endregion

        #region 联网通知

        public static ModLoader.LoaderTask<int, int> ServerLoader = new ModLoader.LoaderTask<int, int>("PCL 服务", (_) => LoadOnlineInfo(), Priority: ThreadPriority.BelowNormal);

        private static void LoadOnlineInfo()
        {
            var UpdateDesire = ModBase.Setup.Get("SystemSystemUpdate");
            var AnnouncementDesire = ModBase.Setup.Get("SystemSystemActivity");
            switch (UpdateDesire)
            {
                case var @case when Operators.ConditionalCompareObjectEqual(@case, 0, false):
                    {
                        if (!IsVerisonLatest())
                        {
                            UpdateStart(true); // 静默更新
                        }

                        break;
                    }
                case var case1 when Operators.ConditionalCompareObjectEqual(case1, 1, false):
                    {
                        NoticeUserUpdate(true);
                        break;
                    }
                case var case2 when Operators.ConditionalCompareObjectEqual(case2, 2, false):
                case var case3 when Operators.ConditionalCompareObjectEqual(case3, 3, false):
                    {
                        return;
                    }
            }
            if (Conversions.ToBoolean(Operators.ConditionalCompareObjectLessEqual(AnnouncementDesire, 1, false)))
            {
                var ShowedAnnounced = ModBase.Setup.Get("SystemSystemAnnouncement").ToString().Split("|".ToCharArray(), StringSplitOptions.RemoveEmptyEntries).ToList();
                var ShowAnnounce = RemoteServer.GetAnnouncementList().content.Where(x => !ShowedAnnounced.Contains(x.id)).ToList();
                ModBase.Log("[System] 需要展示的公告数量：" + ShowAnnounce.Count.ToString());
                ModBase.RunInNewThread(() => { foreach (var item in ShowAnnounce) int SelectedBtn = ModMain.MyMsgBox(item.detail, item.title, item.btn1 is null ? "" : item.btn1.text, item.btn2 is null ? "" : item.btn2.text, "关闭", Button1Action: () => ModEvent.TryStartEvent(item.btn1.command, item.btn1.command_paramter), Button2Action: () => ModEvent.TryStartEvent(item.btn2.command, item.btn2.command_paramter)); });
                ShowedAnnounced.AddRange(ShowAnnounce.Select(x => x.id).ToList());
                ShowedAnnounced = ShowedAnnounced.Distinct().ToList();
                ModBase.Setup.Set("SystemSystemAnnouncement", ShowedAnnounced.Join("|"));
            }
        }

        #endregion

        #region 系统信息
        internal static string CPUName = null;
        /// <summary>
    /// 系统 GPU 信息
    /// </summary>
        internal static List<GPUInfo> GPUs = new List<GPUInfo>();
        /// <summary>
    /// 已安装物理内存大小，单位 MB
    /// </summary>
        internal static long SystemMemorySize = KernelInterop.GetPhysicalMemoryBytes().Total / 1024 / 1024;
        /// <summary>
    /// 系统信息描述，例如 Microsoft Windows 11 专业工作站版 10.0.22635.0
    /// </summary>
        public static string OSInfo = RuntimeInformation.OSDescription + " " + Environment.OSVersion.Version.ToString();
        public class GPUInfo
        {
            internal string Name;
            /// <summary>
        /// 显存大小，单位 MB
        /// </summary>
            internal long Memory;
            internal string DriverVersion;
        }
        /// <summary>
    /// 获取系统信息，例如 CPU 与 GPU，并存储到 CPUName 和 GPUs
    /// </summary>
        internal static void GetSystemInfo()
        {
            // CPU
            try
            {
                var searcher = new ManagementObjectSearcher(@"root\CIMV2", "SELECT * FROM Win32_Processor");

                foreach (ManagementObject queryObj in searcher.Get())
                {
                    CPUName = queryObj["Name"].ToString().Trim();
                    break; // 通常只需要第一个CPU的信息
                }
            }
            catch (Exception ex)
            {
                ModBase.Log(ex, "获取 CPU 信息时出错", ModBase.LogLevel.Normal);
            }

            // GPU
            try
            {
                var searcher = new ManagementObjectSearcher(@"root\CIMV2", "SELECT * FROM Win32_VideoController");

                foreach (ManagementObject queryObj in searcher.Get())
                {
                    var gpuInfo = new GPUInfo();

                    if (queryObj["Name"] is not null)
                    {
                        gpuInfo.Name = Conversions.ToString(queryObj["Name"]);
                    }
                    if (queryObj["AdapterRAM"] is not null)
                    {
                        long ramMB = Conversions.ToLong(queryObj["AdapterRAM"]) / (1024 * 1024);
                        gpuInfo.Memory = ramMB;
                    }
                    if (queryObj["DriverVersion"] is not null)
                    {
                        gpuInfo.DriverVersion = Conversions.ToString(queryObj["DriverVersion"]);
                    }

                    GPUs.Add(gpuInfo);
                }

                ModBase.Log("已获取系统环境信息");
            }
            catch (Exception ex)
            {
                ModBase.Log(ex, "获取 GPU 信息时出错", ModBase.LogLevel.Normal);
            }
        }
        #endregion

        #region 主题

        /// <summary>
    /// 通用的ContextMenu主题刷新方法
    /// </summary>
        private static void RefreshAllContextMenuThemes()
        {
            try
            {
                // 注册全局的ContextMenu主题刷新事件处理器
                EventManager.RegisterClassHandler(typeof(ContextMenu), ContextMenu.OpenedEvent, new RoutedEventHandler(OnContextMenuOpened));

                // 刷新当前打开的ContextMenu
                // 获取当前应用程序中所有的窗口
                ModBase.RunInUi(() => { foreach (Window window in PCL.Application.Current.Windows) RefreshContextMenusInElement(window); });
            }
            catch (Exception ex)
            {
                ModBase.Log(ex, "刷新ContextMenu主题时出错", ModBase.LogLevel.Debug);
            }
        }

        /// <summary>
    /// ContextMenu打开事件处理器，确保在显示时应用正确主题
    /// </summary>
        private static void OnContextMenuOpened(object sender, RoutedEventArgs e)
        {
            try
            {
                if (sender is ContextMenu)
                {
                    ContextMenu contextMenu = (ContextMenu)sender;
                    // 强制重新应用样式
                    contextMenu.ClearValue(FrameworkElement.StyleProperty);
                    contextMenu.UpdateDefaultStyle();
                }
            }
            catch (Exception ex)
            {
                // 忽略个别错误
            }
        }

        /// <summary>
    /// 递归刷新元素及其子元素中的ContextMenu
    /// </summary>
        private static void RefreshContextMenusInElement(DependencyObject element)
        {
            if (element is null)
                return;

            try
            {
                // 检查当前元素是否有ContextMenu
                if (element is FrameworkElement)
                {
                    FrameworkElement fe = (FrameworkElement)element;
                    if (fe.ContextMenu is not null)
                    {
                        // 强制重新应用样式
                        fe.ContextMenu.ClearValue(FrameworkElement.StyleProperty);
                        fe.ContextMenu.UpdateDefaultStyle();
                    }
                }

                // 递归处理子元素
                int childrenCount = VisualTreeHelper.GetChildrenCount(element);
                for (int i = 0, loopTo = childrenCount - 1; i <= loopTo; i++)
                {
                    var child = VisualTreeHelper.GetChild(element, i);
                    RefreshContextMenusInElement(child);
                }
            }
            catch (Exception ex)
            {
                // 忽略个别元素的错误，继续处理其他元素
            }
        }

        #endregion

    }
}