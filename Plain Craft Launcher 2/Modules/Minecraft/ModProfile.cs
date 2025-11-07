using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.VisualBasic;
using Microsoft.VisualBasic.CompilerServices;
using Newtonsoft.Json.Linq;

namespace PCL
{

    public static class ModProfile
    {

        /// <summary>
    /// 当前选定的档案
    /// </summary>
        public static McProfile SelectedProfile = null;
        /// <summary>
    /// 上次选定的档案编号
    /// </summary>
        public static int LastUsedProfile = default;
        /// <summary>
    /// 档案列表
    /// </summary>
        public static List<McProfile> ProfileList = new List<McProfile>();
        public static bool IsCreatingProfile = false;
        /// <summary>
    /// 档案操作日志
    /// </summary>
        public static void ProfileLog(string content, ModBase.LogLevel level = ModBase.LogLevel.Normal)
        {
            string output = "[Profile] " + content;
            ModBase.Log(output, level);
        }

        #region 类型声明
        public class McProfile
        {
            /// <summary>
        /// 档案类型
        /// </summary>
            public ModLaunch.McLoginType Type;
            public string Uuid;
            /// <summary>
        /// 玩家 ID
        /// </summary>
            public string Username;
            /// <summary>
        /// 验证服务器地址，用于第三方验证
        /// </summary>
            public string Server;
            /// <summary>
        /// 验证服务器名称，来自第三方验证服务器返回的 Metadata
        /// </summary>
            public string ServerName;
            public string AccessToken;
            public string RefreshToken;
            /// <summary>
        /// 登录用户名，用于第三方验证
        /// </summary>
            public string Name;
            /// <summary>
        /// 登录密码，用于第三方验证
        /// </summary>
            public string Password;
            /// <summary>
        /// 联网验证档案的验证有效期
        /// </summary>
            public long Expires;
            /// <summary>
        /// 档案描述，暂时没做功能
        /// </summary>
            public string Desc;
            public string ClientToken;
            /// <summary>
        /// 原始 JSON 数据，用于正版验证部分功能
        /// </summary>
            public string RawJson;
            /// <summary>
        /// 用于档案列表头像显示的皮肤 ID
        /// </summary>
            public string SkinHeadId;
            /// <summary>
        /// 用于识别正版档案的 ID 标识符
        /// </summary>
            [Obsolete("暂时弃用，应当使用 AccessToken 与 RefreshToken")]
            public string IdentityId;
        }
        #endregion

        #region 读写档案
        /// <summary>
    /// 重新获取已有档案列表
    /// </summary>
        public static void GetProfile()
        {
            ProfileLog("开始获取本地档案");
            ProfileList.Clear();
            string profilePath = System.IO.Path.Combine(ModBase.PathAppdataConfig, "profiles.json");
            try
            {
                if (!Directory.Exists(ModBase.PathAppdataConfig))
                    Directory.CreateDirectory(ModBase.PathAppdataConfig);
                if (!File.Exists(profilePath))
                {
                    File.Create(profilePath).Close();
                    ModBase.WriteFile(profilePath, "{\"lastUsed\":0,\"profiles\":[]}", false); // 创建档案列表文件
                }
                var profileJobj = JObject.Parse(ModBase.ReadFile(profilePath));
                LastUsedProfile = (int)profileJobj["lastUsed"];
                JArray profileListJobj = (JArray)profileJobj["profiles"];
                foreach (var Profile in profileListJobj)
                {
                    McProfile newProfile = null;
                    if ((string)Profile["type"] == "microsoft")
                    {
                        newProfile = new McProfile()
                        {
                            Type = ModLaunch.McLoginType.Ms,
                            Uuid = (string)Profile["uuid"],
                            Username = (string)Profile["username"],
                            AccessToken = ModSecret.SecretDecrypt((string)Profile["accessToken"]),
                            RefreshToken = ModSecret.SecretDecrypt((string)Profile["refreshToken"]),
                            Expires = (long)Profile["expires"],
                            Desc = (string)Profile["desc"],
                            RawJson = ModSecret.SecretDecrypt((string)Profile["rawJson"]),
                            SkinHeadId = (string)Profile["skinHeadId"]
                        };
                    }
                    else if ((string)Profile["type"] == "authlib")
                    {
                        newProfile = new McProfile()
                        {
                            Type = ModLaunch.McLoginType.Auth,
                            Uuid = (string)Profile["uuid"],
                            Username = (string)Profile["username"],
                            AccessToken = ModSecret.SecretDecrypt((string)Profile["accessToken"]),
                            RefreshToken = ModSecret.SecretDecrypt((string)Profile["refreshToken"]),
                            Expires = (long)Profile["expires"],
                            Server = (string)Profile["server"],
                            ServerName = (string)Profile["serverName"],
                            Name = ModSecret.SecretDecrypt((string)Profile["name"]),
                            Password = ModSecret.SecretDecrypt((string)Profile["password"]),
                            ClientToken = ModSecret.SecretDecrypt((string)Profile["clientToken"]),
                            Desc = (string)Profile["desc"],
                            SkinHeadId = (string)Profile["skinHeadId"]
                        };
                    }
                    else
                    {
                        newProfile = new McProfile()
                        {
                            Type = ModLaunch.McLoginType.Legacy,
                            Uuid = (string)Profile["uuid"],
                            Username = (string)Profile["username"],
                            Desc = (string)Profile["desc"],
                            SkinHeadId = (string)Profile["skinHeadId"]
                        };
                    }
                    ProfileList.Add(newProfile);
                }
                ProfileLog($"获取到 {ProfileList.Count} 个档案");
            }
            catch (Exception ex)
            {
                try
                {
                    string profilePathBak = System.IO.Path.Combine(ModBase.PathAppdataConfig, $"profiles.json.bak{DateTime.Now.ToBinary()}");
                    File.Move(profilePath, profilePathBak);
                }
                catch (Exception ex1)
                {
                }
                ModBase.Log(ex, "档案数据读取失败，文件可能意外损坏。已对档案文件进行备份重置。", ModBase.LogLevel.Msgbox);
            }
        }

        /// <summary>
    /// 以当前的档案列表写入配置文件
    /// </summary>
        public static void SaveProfile(JArray listJson = null)
        {
            try
            {
                var json = new JObject();
                if (listJson is not null)
                {
                    json = new JObject() { { "lastUsed", LastUsedProfile }, { "profiles", listJson } };
                }
                else
                {
                    var list = new JArray();
                    foreach (var Profile in ProfileList)
                    {
                        JObject profileJobj = null;
                        if (Profile.Type == ModLaunch.McLoginType.Ms)
                        {
                            profileJobj = new JObject() { { "type", "microsoft" }, { "uuid", Profile.Uuid }, { "username", Profile.Username }, { "accessToken", ModSecret.SecretEncrypt(Profile.AccessToken) }, { "refreshToken", ModSecret.SecretEncrypt(Profile.RefreshToken) }, { "expires", Profile.Expires }, { "desc", Profile.Desc }, { "rawJson", ModSecret.SecretEncrypt(Profile.RawJson) }, { "skinHeadId", Profile.SkinHeadId } };
                        }
                        else if (Profile.Type == ModLaunch.McLoginType.Auth)
                        {
                            profileJobj = new JObject() { { "type", "authlib" }, { "uuid", Profile.Uuid }, { "username", Profile.Username }, { "accessToken", ModSecret.SecretEncrypt(Profile.AccessToken) }, { "refreshToken", ModSecret.SecretEncrypt(Profile.RefreshToken) }, { "expires", Profile.Expires }, { "server", Profile.Server }, { "serverName", Profile.ServerName }, { "name", ModSecret.SecretEncrypt(Profile.Name) }, { "password", ModSecret.SecretEncrypt(Profile.Password) }, { "clientToken", ModSecret.SecretEncrypt(Profile.ClientToken) }, { "desc", Profile.Desc }, { "skinHeadId", Profile.SkinHeadId } };
                        }
                        else
                        {
                            profileJobj = new JObject() { { "type", "offline" }, { "uuid", Profile.Uuid }, { "username", Profile.Username }, { "desc", Profile.Desc }, { "skinHeadId", Profile.SkinHeadId } };
                        }
                        list.Add(profileJobj);
                    }
                    ProfileLog($"开始保存档案，共 {list.Count} 个");
                    json = new JObject() { { "lastUsed", LastUsedProfile }, { "profiles", list } };
                }
                string tempFile = System.IO.Path.Combine(ModBase.PathAppdata, "profiles.json.tmp");
                string actualFile = System.IO.Path.Combine(ModBase.PathAppdata, "profiles.json");
                string bakFile = System.IO.Path.Combine(ModBase.PathAppdata, "profiles.json.bak");
                File.WriteAllBytes(tempFile, Encoding.UTF8.GetBytes(json.ToString(Newtonsoft.Json.Formatting.None)));
                if (File.Exists(actualFile))
                {
                    File.Replace(tempFile, actualFile, bakFile);
                }
                else
                {
                    File.Move(tempFile, actualFile);
                }
                ProfileLog($"档案已保存");
            }
            catch (Exception ex)
            {
                ModBase.Log(ex, "写入档案列表失败", ModBase.LogLevel.Feedback);
            }
        }
        #endregion

        #region 新建与编辑
        /// <summary>
    /// 新建档案
    /// </summary>
        public static void CreateProfile()
        {
            int? selectedAuthTypeNum = default; // 验证类型序号
            ModBase.RunInUiWait(() =>
                {
                    var authTypeList = new List<PCL.IMyRadio>()
                    {
                                new PCL.MyListItem()
                    {
                                Title = "正版验证",
                                Type = PCL.MyListItem.CheckType.RadioBox,
                                Logo = ModBase.Logo.IconButtonAuth
                            },
                                new PCL.MyListItem()
                    {
                                Title = "第三方验证",
                                Type = PCL.MyListItem.CheckType.RadioBox,
                                Logo = ModBase.Logo.IconButtonThirdparty
                            },
                            new PCL.MyListItem()
                    {
                                Title = "离线验证",
                                Type = PCL.MyListItem.CheckType.RadioBox,
                                Logo = ModBase.Logo.IconButtonOffline
                            }
                            };
                    selectedAuthTypeNum = ModMain.MyMsgBoxSelect(authTypeList, "新建档案 - 选择验证类型", "继续", "取消");
                });
            if (selectedAuthTypeNum is null)
                return;
            IsCreatingProfile = true;
            if (selectedAuthTypeNum.HasValue && selectedAuthTypeNum.Value == 0) // 正版验证
            {
                ModBase.RunInUi(() => ModMain.FrmLaunchLeft.RefreshPage(true, ModLaunch.McLoginType.Ms));
            }
            else if (selectedAuthTypeNum.HasValue && selectedAuthTypeNum.Value == 1) // 第三方验证
            {
                ModBase.RunInUi(() => ModMain.FrmLaunchLeft.RefreshPage(true, ModLaunch.McLoginType.Auth));
            }
            else // 离线验证
            {
                ModBase.RunInUi(() => ModMain.FrmLaunchLeft.RefreshPage(true, ModLaunch.McLoginType.Legacy));
            }
        }
        /// <summary>
    /// 编辑当前档案的 ID
    /// </summary>
        public static void EditProfileId()
        {
            if (SelectedProfile.Type == ModLaunch.McLoginType.Ms)
            {
                string newUsername = null;
                ModBase.RunInUiWait(() => newUsername = ModMain.MyMsgBoxInput("输入新的玩家 ID", "玩家 ID 只能每 30 天更改一次名称，请谨慎考虑！", DefaultInput: SelectedProfile.Username, ValidateRules: new System.Collections.ObjectModel.Collection<ValidateType>() { new ValidateLength(3, 16), new ValidateRegex("([A-z]|[0-9]|_)+") }, HintText: "3 - 16 个字符，只可以包含大小写字母、数字、下划线", Button1: "确认", Button2: "取消"));
                if (string.IsNullOrEmpty(newUsername))
                    return;
                if (string.IsNullOrWhiteSpace(newUsername))
                {
                    ModMain.Hint("欲设置的玩家名称为空");
                    return;
                }
                if (ModMain.MyMsgBox("注意：玩家 ID 只能每 30 天更改一次，请务必谨慎考虑！", "确认修改", "继续修改", "取消", IsWarn: true) == 2)
                    return;
                // 更新档案信息
                // 刷新页面信息
                ModBase.RunInNewThread(() => { try { JObject checkResult = (JObject)ModBase.GetJson(ModNet.NetRequestRetry($"https://api.minecraftservices.com/minecraft/profile/name/{newUsername}/available", "GET", null, null, Headers: new Dictionary<string, string>() { { "Authorization", "Bearer " + SelectedProfile.AccessToken } })); if ((string)checkResult["status"] == "DUPLICATE") { ModMain.MyMsgBox("此 ID 已被使用，请换一个 ID。", "ID 修改失败", "确认", IsWarn: true); return; } else if ((string)checkResult["status"] == "NOT_ALLOWED") { ModMain.MyMsgBox("此 ID 包含了除大小写字母、数字、下划线以外的不合法字符。", "ID 修改失败", "确认", IsWarn: true); return; } string result = ModNet.NetRequestRetry($"https://api.minecraftservices.com/minecraft/profile/name/{newUsername}", "PUT", "", "application/json", Conversions.ToBoolean(2), new Dictionary<string, string>() { { "Authorization", "Bearer " + SelectedProfile.AccessToken } }); JObject resultJson = (JObject)ModBase.GetJson(result); ModMain.Hint($"玩家 ID 修改成功，当前 ID 为：{resultJson["name"]}", ModMain.HintType.Finish); ProfileList.Remove(SelectedProfile); SelectedProfile.Username = (string)resultJson["name"]; ProfileList.Add(SelectedProfile); LastUsedProfile = ProfileList.Count - 1; ModMain.FrmLaunchLeft.RefreshPage(true); SaveProfile(); } catch (HttpRequestException ex) { string exSummary = ex.ToString(); if (exSummary.Contains("403")) { ModMain.MyMsgBox("首次更改 ID 后，必须等待 30 天后才能再次修改 ID，你可以前往官网查询具体时间。", "ID 修改失败", "我知道了"); } else { ModBase.Log(ex, "修改档案 ID 失败", ModBase.LogLevel.Msgbox); } return; } });
            }


            else if (SelectedProfile.Type == ModLaunch.McLoginType.Auth)
            {
                string server = SelectedProfile.Server;
                ModBase.OpenWebsite(server.ToString().Replace("/api/yggdrasil/authserver" + (server.EndsWithF("/") ? "/" : ""), "/user/profile"));
            }
            else
            {
                string newUsername = null;
                ModBase.RunInUiWait(() => newUsername = ModMain.MyMsgBoxInput("输入新的玩家 ID", DefaultInput: SelectedProfile.Username, ValidateRules: new System.Collections.ObjectModel.Collection<ValidateType>() { new ValidateLength(3, 16), new ValidateRegex("([A-z]|[0-9]|_)+") }, HintText: "3 - 16 个字符，只可以包含大小写字母、数字、下划线", Button1: "确认", Button2: "取消"));
                if (string.IsNullOrEmpty(newUsername))
                    return;
                EditOfflineUuid(SelectedProfile, GetOfflineUuid(newUsername));
            }
        }
        /// <summary>
    /// 编辑离线档案的 UUID
    /// </summary>
    /// <param name="profile">目标档案</param>
        public static void EditOfflineUuid(McProfile profile, string uuid = null)
        {
            int profileIndex = ProfileList.IndexOf(profile);
            string newUuid;
            if (uuid is not null)
            {
                newUuid = uuid;
                goto Write;
            }
            int uuidType;
            int? uuidTypeInput = default;
            ModBase.RunInUiWait(() =>
                {
                    var uuidTypeList = new List<PCL.IMyRadio>() { new PCL.MyRadioBox() { Text = "行业规范 UUID（推荐）" }, new PCL.MyRadioBox() { Text = "官方版 PCL UUID（若单人存档的部分信息丢失，可尝试此项）" }, new PCL.MyRadioBox() { Text = "自定义" } };
                    uuidTypeInput = ModMain.MyMsgBoxSelect(uuidTypeList, "新建档案 - 选择 UUID 类型", "继续", "取消");
                });
            if (uuidTypeInput is null)
                return;
            uuidType = (int)uuidTypeInput;
            if (uuidType == 0)
            {
                newUuid = GetOfflineUuid(profile.Username, false);
            }
            else if (uuidType == 1)
            {
                newUuid = GetOfflineUuid(profile.Username, isLegacy: true);
            }
            else
            {
                newUuid = ModMain.MyMsgBoxInput($"更改档案 {profile.Username} 的 UUID", DefaultInput: profile.Uuid, HintText: "32 位，不含连字符", ValidateRules: new System.Collections.ObjectModel.Collection<ValidateType>() { new ValidateLength(32, 32), new ValidateRegex("([A-z]|[0-9]){32}", "UUID 只应该包括英文字母和数字！") }, Button1: "继续", Button2: "取消");
            }
            if (string.IsNullOrEmpty(newUuid))
                return;
            Write:
            ;

            ProfileList[profileIndex].Uuid = newUuid;
            SelectedProfile = ProfileList[profileIndex];
            SaveProfile();
            ModMain.Hint("档案信息已保存！", ModMain.HintType.Finish);
        }
        /// <summary>
    /// 编辑指定档案的验证服务器显示名称
    /// </summary>
        public static void EditAuthServerName(McProfile profile, string serverName)
        {
            int profileIndex = ProfileList.IndexOf(profile);
            ProfileList[profileIndex].ServerName = serverName;
            SaveProfile();
            ModMain.Hint("档案信息已保存！", ModMain.HintType.Finish);
        }
        /// <summary>
    /// 删除特定档案
    /// </summary>
    /// <param name="profile">目标档案</param>
        public static void RemoveProfile(McProfile profile)
        {
            ProfileList.Remove(profile);
            LastUsedProfile = default;
            SaveProfile();
            ModMain.Hint("档案删除成功！", ModMain.HintType.Finish);
        }
        #endregion

        #region 导入与导出
        public static void MigrateProfile()
        {
            int @type = 3;
            if (ProfileList.Any())
            {
                ModBase.RunInUiWait(() => type = ModMain.MyMsgBox($"PCL CE 支持导入 HMCL 的全局账户列表，抑或是导出档案列表至 HMCL 全局账户列表。{Constants.vbCrLf}你想要...？", "导入 / 导出档案", "导入", "导出", "取消", ForceWait: true));
                if (type == 3)
                    return;
            }
            else
            {
                ModBase.RunInUiWait(() => type = ModMain.MyMsgBox($"PCL CE 支持导入 HMCL 的全局账户列表，抑或是导出档案列表至 HMCL 全局账户列表。{Constants.vbCrLf}由于目前 PCL CE 不存在任何可用档案，无法导出档案。", "导入 / 导出档案", "导入", "取消", ForceWait: true));
                if (type == 2)
                    return;
            }
            string outsidePath = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData) + @"\.hmcl\accounts.json";
            if (type == 1) // 导入
            {
                ModMain.Hint("正在导入，请稍后...", ModMain.HintType.Info);
                ModBase.RunInNewThread(() =>
                    {
                        JArray importList;
                        try
                        {
                            importList = JArray.Parse(ModBase.ReadFile(outsidePath));
                        }
                        catch (Exception ex)
                        {
                            importList = new JArray();
                        }
                        var outputList = new List<McProfile>();
                        int importNum = 0;
                        foreach (var Profile in importList)
                        {
                            McProfile newProfile = null;
                            bool isDuplicated = false;
                            if ((string)Profile["type"] == "microsoft")
                            {
                                foreach (var ExistProfile in ProfileList)
                                {
                                    if (ExistProfile.Type == ModLaunch.McLoginType.Ms && ExistProfile.Uuid == (string)Profile["uuid"]) // 不检查玩家 ID，因为可能改了名字还没刷新
                                    {
                                        isDuplicated = true;
                                        break;
                                    }
                                }
                                newProfile = new McProfile()
                                {
                                    Type = ModLaunch.McLoginType.Ms,
                                    Uuid = (string)Profile["uuid"],
                                    Username = (string)Profile["displayName"],
                                    AccessToken = "",
                                    Expires = 1743779140286L,
                                    Desc = "",
                                    RawJson = "",
                                    SkinHeadId = ""
                                };
                                if (!isDuplicated)
                                    outputList.Add(newProfile);
                            }
                            else if ((string)Profile["type"] == "authlibInjector")
                            {
                                newProfile = new McProfile()
                                {
                                    Type = ModLaunch.McLoginType.Auth,
                                    Uuid = (string)Profile["uuid"],
                                    Username = (string)Profile["displayName"],
                                    AccessToken = "",
                                    RefreshToken = "",
                                    Expires = 1743779140286L,
                                    Server = (string)Profile["serverBaseURL"],
                                    ServerName = "",
                                    Name = (string)Profile["username"],
                                    Password = "",
                                    ClientToken = (string)Profile["clientToken"],
                                    Desc = "",
                                    SkinHeadId = ""
                                };
                                string response = null;
                                try
                                {
                                    response = Conversions.ToString(ModNet.NetGetCodeByRequestRetry(newProfile.Server.Replace("/authserver", ""), Encoding.UTF8));
                                    string serverName = JObject.Parse(response)["meta"]["serverName"].ToString();
                                    newProfile.ServerName = serverName;
                                }
                                catch (Exception ex)
                                {
                                    ProfileLog("获取服务器名称失败，继续档案添加流程: " + ex.ToString());
                                }
                                outputList.Add(newProfile);
                            }
                            else
                            {
                                newProfile = new McProfile()
                                {
                                    Type = ModLaunch.McLoginType.Legacy,
                                    Uuid = (string)Profile["uuid"],
                                    Username = (string)Profile["username"],
                                    Desc = "",
                                    SkinHeadId = ""
                                };
                                outputList.Add(newProfile);
                            }
                            importNum += 1;
                        }
                        foreach (var Profile in outputList)
                            ProfileList.Add(Profile);
                        SaveProfile();
                        ModMain.Hint($"已导入 {importNum} 个档案，部分档案可能需要重新验证密码！", ModMain.HintType.Finish);
                        ModBase.RunInUi(() => ModMain.FrmLoginProfile.RefreshProfileList());
                    }, "Profile Import");
            }
            else // 导出
            {
                ModMain.Hint("正在导出，请稍后...", ModMain.HintType.Info);
                JArray existList;
                try
                {
                    existList = JArray.Parse(ModBase.ReadFile(outsidePath));
                }
                catch (Exception ex)
                {
                    existList = new JArray();
                }
                var outputList = new JArray();
                int outputNum = 0;
                foreach (var Profile in ProfileList)
                {
                    JObject newProfile = null;
                    if (Profile.Type == ModLaunch.McLoginType.Ms)
                    {
                        newProfile = new JObject() { { "uuid", Profile.Uuid }, { "displayName", Profile.Username }, { "tokenType", "Bearer" }, { "accessToken", "" }, { "refreshToken", "" }, { "notAfter", 1743779140286L }, { "userid", "" }, { "type", "microsoft" } };
                    }
                    else if (Profile.Type == ModLaunch.McLoginType.Auth)
                    {
                        newProfile = new JObject() { { "serverBaseURL", Profile.Server }, { "clientToken", "" }, { "displayName", Profile.Username }, { "accessToken", "" }, { "type", "authlibInjector" }, { "uuid", Profile.Uuid }, { "username", Profile.Name } };
                    }
                    else
                    {
                        newProfile = new JObject() { { "uuid", Profile.Uuid }, { "username", Profile.Username }, { "type", "offline" } };
                    }
                    outputList.Add(newProfile);
                    outputNum += 1;
                }
                foreach (var Profile in outputList)
                    existList.Add(Profile);
                ModBase.WriteFile(outsidePath, existList.ToString());
                ModMain.Hint($"已导出 {outputNum} 个档案，部分档案可能需要重新验证密码！", ModMain.HintType.Finish);
            }
        }
        #endregion

        #region 离线 UUID 获取
        /// <summary>
    /// 获取离线 UUID
    /// </summary>
    /// <param name="userName">玩家 ID</param>
    /// <param name="isSplited">返回的 UUID 是否有连字符分割</param>
    /// <param name="isLegacy">是否使用旧版 PCL 生成方式，若为 True 则返回的 UUID 总是不带连字符</param>
        public static string GetOfflineUuid(string userName, bool isSplited = false, bool isLegacy = false)
        {
            if (isLegacy)
            {
                string fullUuid = ModBase.StrFill(userName.Length.ToString("X"), "0", 16) + ModBase.StrFill(ModBase.GetHash(userName).ToString("X"), "0", 16);
                return fullUuid.Substring(0, 12) + "3" + fullUuid.Substring(13, 3) + "9" + fullUuid.Substring(17, 15);
            }
            else
            {
                var md5Hash = MD5.Create();
                byte[] hash = md5Hash.ComputeHash(Encoding.UTF8.GetBytes("OfflinePlayer:" + userName));
                hash[6] = (byte)(hash[6] & 0xF);
                hash[6] = (byte)(hash[6] | 0x30);
                hash[8] = (byte)(hash[8] & 0x3F);
                hash[8] = (byte)(hash[8] | 0x80);
                var parsed = new Guid(ToUuidString(hash));
                ProfileLog("获取到离线 UUID: " + parsed.ToString());
                if (isSplited)
                {
                    return parsed.ToString();
                }
                else
                {
                    return parsed.ToString().Replace("-", "");
                }
            }
        }
        private static string ToUuidString(byte[] bytes)
        {
            long msb = 0L;
            long lsb = 0L;
            for (int i = 0; i <= 7; i++)
                msb = msb << 8 | (long)(bytes[i] & 0xFF);
            for (int i = 8; i <= 15; i++)
                lsb = lsb << 8 | (long)(bytes[i] & 0xFF);
            return Conversions.ToString(Operators.AddObject(Operators.AddObject(Operators.AddObject(Operators.AddObject(Operators.AddObject(Operators.AddObject(Operators.AddObject(Operators.AddObject(Digits(msb >> 32, 8), "-"), Digits(msb >> 16, 4)), "-"), Digits(msb, 4)), "-"), Digits(lsb >> 48, 4)), "-"), Digits(lsb, 12)));
        }
        private static object Digits(long val, int digs)
        {
            long hi = 1L << digs * 4;
            return (hi | val & hi - 1L).ToString("X").Substring(1);
        }
        #endregion

        #region 档案信息获取
        /// <summary>
    /// 获取档案详情信息用于显示
    /// </summary>
    /// <param name="profile">目标档案</param>
    /// <returns>显示的详情信息</returns>
        public static object GetProfileInfo(McProfile profile)
        {
            string info = null;
            if (profile.Type == ModLaunch.McLoginType.Auth)
            {
                info += "第三方验证";
                if (!string.IsNullOrWhiteSpace(profile.ServerName))
                    info += $" / {profile.ServerName}";
            }
            else if (profile.Type == ModLaunch.McLoginType.Ms)
            {
                info += "正版验证";
            }
            else
            {
                info += "离线验证";
            }
            if (!string.IsNullOrWhiteSpace(profile.Desc))
                info += $"，{profile.Desc}";
            return info;
        }
        /// <summary>
    /// 获取当前档案的验证信息。
    /// <param name="targetAuthType">验证类型，若为新档案需填</param>
    /// </summary>
        public static ModLaunch.McLoginData GetLoginData(ModLaunch.McLoginType targetAuthType = default)
        {
            ModLaunch.McLoginType authType = default;
            if (SelectedProfile is null) // 新档案
            {
                if (targetAuthType != default)
                {
                    authType = targetAuthType;
                }
                else
                {
                    authType = ModLaunch.McLoginType.Legacy;
                }
                if (authType == ModLaunch.McLoginType.Auth)
                {
                    return new ModLaunch.McLoginServer(ModLaunch.McLoginType.Auth)
                    {
                        Description = "Authlib-Injector",
                        Type = ModLaunch.McLoginType.Auth,
                        IsExist = ModMain.FrmLoginAuth is null
                    };
                }
                else if (authType == ModLaunch.McLoginType.Ms)
                {
                    return new ModLaunch.McLoginMs();
                }
                else
                {
                    return new ModLaunch.McLoginLegacy();
                }
            }
            else // 已有档案
            {
                authType = SelectedProfile.Type;
                if (authType == ModLaunch.McLoginType.Auth)
                {
                    return new ModLaunch.McLoginServer(ModLaunch.McLoginType.Auth)
                    {
                        BaseUrl = SelectedProfile.Server,
                        UserName = SelectedProfile.Name,
                        Password = SelectedProfile.Password,
                        Description = "Authlib-Injector",
                        Type = ModLaunch.McLoginType.Auth,
                        IsExist = ModMain.FrmLoginAuth is null
                    };
                }
                else if (authType == ModLaunch.McLoginType.Ms)
                {
                    if (ModLaunch.McLoginMsLoader.State == ModBase.LoadState.Finished)
                    {
                        return new ModLaunch.McLoginMs()
                        {
                            OAuthRefreshToken = SelectedProfile.RefreshToken,
                            UserName = SelectedProfile.Username,
                            AccessToken = SelectedProfile.AccessToken,
                            Uuid = SelectedProfile.Uuid,
                            ProfileJson = SelectedProfile.RawJson
                        };
                    }
                    else
                    {
                        return new ModLaunch.McLoginMs() { OAuthRefreshToken = SelectedProfile.RefreshToken, UserName = SelectedProfile.Name };
                    }
                }
                else
                {
                    return new ModLaunch.McLoginLegacy() { UserName = SelectedProfile.Username, Uuid = SelectedProfile.Uuid };
                }
            }
        }
        /// <summary>
    /// 检查当前档案是否有效
    /// </summary>
    /// <returns>若档案验证有效，则返回空字符串，否则返回错误原因</returns>
        public static object IsProfileValid()
        {
            switch (SelectedProfile.Type)
            {
                case ModLaunch.McLoginType.Legacy:
                    {
                        if (string.IsNullOrEmpty(SelectedProfile.Username.Trim()))
                            return "玩家名不能为空！";
                        if (SelectedProfile.Username.Contains("\""))
                            return "玩家名不能包含英文引号！";
                        if (ModMinecraft.McInstanceCurrent is not null && (ModMinecraft.McInstanceCurrent.Version.McCodeMain == 20 && ModMinecraft.McInstanceCurrent.Version.McCodeSub >= 3 || ModMinecraft.McInstanceCurrent.Version.McCodeMain > 20) && SelectedProfile.Username.Trim().Length > 16)
                        {
                            return "自 1.20.3 起，玩家名至多只能包含 16 个字符！";
                        }
                        return "";
                    }
                case ModLaunch.McLoginType.Ms:
                    {
                        return "";
                    }
                case ModLaunch.McLoginType.Auth:
                    {
                        return "";
                    }
            }
            return "未知的验证方式";
        }
        #endregion

        #region 皮肤
        private static bool _isMsSkinChanging = false;
        public static void ChangeSkinMs()
        {
            // 检查条件，获取新皮肤
            if (_isMsSkinChanging)
            {
                ModMain.Hint("正在更改皮肤中，请稍候！");
                return;
            }
            if (ModLaunch.McLoginLoader.State == ModBase.LoadState.Failed)
            {
                ModMain.Hint("登录失败，无法更改皮肤！", ModMain.HintType.Critical);
                return;
            }
            var skinInfo = ModMinecraft.McSkinSelect();
            if (!skinInfo.IsVaild)
                return;
            ModMain.Hint("正在更改皮肤……");
            _isMsSkinChanging = true;
            // 开始实际获取

            // 获取登录信息

            // 获取新皮肤地址
            ModBase.RunInNewThread(() => { try { Retry:; if (ModLaunch.McLoginMsLoader.State == ModBase.LoadState.Loading) ModLaunch.McLoginMsLoader.WaitForExit(); if (ModLaunch.McLoginMsLoader.State != ModBase.LoadState.Finished) ModLaunch.McLoginMsLoader.WaitForExit(GetLoginData()); if (ModLaunch.McLoginMsLoader.State != ModBase.LoadState.Finished) { ModMain.Hint("登录失败，无法更改皮肤！", ModMain.HintType.Critical); return; } string accessToken = SelectedProfile.AccessToken; var headers = new Dictionary<string, string>(); headers.Add("Authorization", $"Bearer {accessToken}"); headers.Add("Accept", "*/*"); headers.Add("User-Agent", "MojangSharp/0.1"); var contents = new MultipartFormDataContent() { { new StringContent(skinInfo.IsSlim ? "slim" : "classic"), "variant" }, { new ByteArrayContent(ModBase.ReadFileBytes(skinInfo.LocalFile)), "file", ModBase.GetFileNameFromPath(skinInfo.LocalFile) } }; string res = ModNet.NetRequestRetry("https://api.minecraftservices.com/minecraft/profile/skins", "POST", contents, null, Headers: headers); if (res.Contains("request requires user authentication")) { ModMain.Hint("正在登录，将在登录完成后继续更改皮肤……"); ModLaunch.McLoginMsLoader.Start(GetLoginData(), IsForceRestart: true); goto Retry; } else if (res.Contains("\"error\"")) { ModMain.Hint(Conversions.ToString(Operators.ConcatenateObject("更改皮肤失败：", ModBase.GetJson(res)("error"))), ModMain.HintType.Critical); return; } ModBase.Log("[Skin] 皮肤修改返回值：" + Constants.vbCrLf + res); JObject resultJson = (JObject)ModBase.GetJson(res); if (resultJson.ContainsKey("errorMessage")) throw new Exception(resultJson["errorMessage"].ToString()); foreach (JObject skin in resultJson["skins"]) { if (skin["state"].ToString() == "ACTIVE") { PCL.MySkin.ReloadCache((string)skin["url"]); return; } } throw new Exception("未知错误（" + res + "）"); } catch (Exception ex) { if (ex.GetType().Equals(typeof(TaskCanceledException))) { ModMain.Hint("更改皮肤失败：与 Mojang 皮肤服务器的连接超时，请检查你的网络是否通畅！", ModMain.HintType.Critical); } else { ModBase.Log(ex, "更改皮肤失败", ModBase.LogLevel.Hint); } } finally { _isMsSkinChanging = false; } }, "Ms Skin Upload"); // 等待登录结束
                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                   // #5309
        }
        #endregion

        #region 旧版迁移
        /// <summary>
    /// 从旧版配置文件迁移档案，不能在 UI 线程调用
    /// </summary>
        public static void MigrateOldProfile()
        {
            ProfileLog("开始从旧版配置迁移档案");
            int profileCount = 0;
            // 正版档案
            if (Conversions.ToBoolean(!Operators.ConditionalCompareObjectEqual(ModBase.Setup.Get("LoginMsJson"), "{}", false)))
            {
                JObject oldMsJson = (JObject)ModBase.GetJson(Conversions.ToString(ModBase.Setup.Get("LoginMsJson")));
                ProfileLog($"找到 {oldMsJson.Count} 个旧版正版档案信息");
                foreach (KeyValuePair<string, JToken> Profile in oldMsJson)
                {
                    var newProfile = new McProfile() { Username = Profile.Key, Uuid = Conversions.ToString(McLoginMojangUuid(Profile.Key, false)), Type = ModLaunch.McLoginType.Ms };
                    ProfileList.Add(newProfile);
                    profileCount += 1;
                }
                SaveProfile();
                ProfileLog("旧版正版档案迁移完成");
                ModBase.Setup.Reset("LoginMsJson");
            }
            else
            {
                ProfileLog("无旧版正版档案信息");
            }
            // 离线档案
            if (!string.IsNullOrWhiteSpace(Conversions.ToString(ModBase.Setup.Get("LoginLegacyName"))))
            {
                string[] oldOfflineInfo = (string[])((dynamic)ModBase.Setup.Get("LoginLegacyName")).Split("¨");
                ProfileLog($"找到 {oldOfflineInfo.Count()} 个旧版离线档案信息");
                foreach (var OfflineId in oldOfflineInfo)
                {
                    var newProfile = new McProfile() { Username = OfflineId, Uuid = GetOfflineUuid(OfflineId, isLegacy: true), Type = ModLaunch.McLoginType.Legacy }; // 迁移的档案默认使用旧版 UUID 生成方式以避免存档丢失
                    ProfileList.Add(newProfile);
                    profileCount += 1;
                }
                SaveProfile();
                ProfileLog("旧版离线档案迁移完成");
                ModBase.Setup.Reset("LoginLegacyName");
            }
            else
            {
                ProfileLog("无旧版离线档案信息");
            }
            // 第三方验证档案
            if (!(string.IsNullOrWhiteSpace(Conversions.ToString(ModBase.Setup.Get("CacheAuthName"))) || string.IsNullOrWhiteSpace(Conversions.ToString(ModBase.Setup.Get("CacheAuthUuid"))) || string.IsNullOrWhiteSpace(Conversions.ToString(ModBase.Setup.Get("CacheAuthServerServer"))) || string.IsNullOrWhiteSpace(Conversions.ToString(ModBase.Setup.Get("CacheAuthUsername"))) || string.IsNullOrWhiteSpace(Conversions.ToString(ModBase.Setup.Get("CacheAuthPass")))))
            {
                ProfileLog($"找到旧版第三方验证档案信息");
                var newProfile = new McProfile()
                {
                    Username = Conversions.ToString(ModBase.Setup.Get("CacheAuthName")),
                    Uuid = Conversions.ToString(ModBase.Setup.Get("CacheAuthUuid")),
                    Name = Conversions.ToString(ModBase.Setup.Get("CacheAuthUsername")),
                    Password = Conversions.ToString(ModBase.Setup.Get("CacheAuthPass")),
                    Server = Conversions.ToString(Operators.ConcatenateObject(ModBase.Setup.Get("CacheAuthServerServer"), "/authserver")),
                    Type = ModLaunch.McLoginType.Auth
                };
                ProfileList.Add(newProfile);
                SaveProfile();
                ProfileLog("旧版第三方验证档案迁移完成");
                profileCount += 1;
                ModBase.Setup.Reset("CacheAuthName");
                ModBase.Setup.Reset("CacheAuthUuid");
                ModBase.Setup.Reset("CacheAuthServerServer");
                ModBase.Setup.Reset("CacheAuthUsername");
                ModBase.Setup.Reset("CacheAuthPass");
            }
            else
            {
                ProfileLog("无旧版第三方验证档案信息");
            }
            if (!(profileCount == 0))
                ModMain.Hint($"已自动从旧版配置文件迁移档案，共迁移了 {profileCount} 个档案");
            ProfileLog("档案迁移结束");
        }
        #endregion

        #region 获取正版档案 UUID
        /// <summary>
    /// 根据用户名返回对应 UUID，需要多线程
    /// </summary>
    /// <param name="name">玩家 ID</param>
        public static object McLoginMojangUuid(string name, bool throwOnNotFound)
        {
            if (name.Trim().Length == 0)
                return ModBase.StrFill("", "0", 32);
            // 从缓存获取
            string uuid = ModBase.ReadIni(ModBase.PathTemp + @"Cache\Uuid\Mojang.ini", name, "");
            if (Strings.Len(uuid) == 32)
                return uuid;
            // 从官网获取
            try
            {
                JObject gotJson = null;
                bool finished = false;
                ModBase.RunInNewThread(() => { try { gotJson = (JObject)ModNet.NetGetCodeByRequestRetry("https://api.mojang.com/users/profiles/minecraft/" + name, IsJson: true); } catch (Exception ex) { } finally { finished = true; } }, $"{name} Uuid Get");
                while (!finished)
                    Thread.Sleep(50);
                if (gotJson is null)
                    throw new FileNotFoundException("正版玩家档案不存在（" + name + "）");
                uuid = (string)(gotJson["id"] ?? "");
            }
            catch (Exception ex)
            {
                ModBase.Log(ex, "从官网获取正版 UUID 失败（" + name + "）");
                if (!throwOnNotFound && ex.GetType().Name == "FileNotFoundException")
                {
                    uuid = GetOfflineUuid(name, isLegacy: true); // 玩家档案不存在
                }
                else
                {
                    throw new Exception("从官网获取正版 UUID 失败", ex);
                }
            }
            // 写入缓存
            if (!(Strings.Len(uuid) == 32))
                throw new Exception("获取的正版 UUID 长度不足（" + uuid + "）");
            ModBase.WriteIni(ModBase.PathTemp + @"Cache\Uuid\Mojang.ini", name, uuid);
            return uuid;
        }
        #endregion

    }
}