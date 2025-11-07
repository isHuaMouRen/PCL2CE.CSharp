using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.VisualBasic;
using Microsoft.VisualBasic.CompilerServices;
using Microsoft.VisualBasic.FileIO;
using Newtonsoft.Json.Linq;

namespace PCL
{

    public partial class PageInstanceOverall
    {

        private bool IsLoad = false;

        public PageInstanceOverall()
        {
            this.Loaded += PageSetupLaunch_Loaded;
        }
        private void PageSetupLaunch_Loaded(object sender, RoutedEventArgs e)
        {

            // 重复加载部分
            this.PanBack.ScrollToHome();

            // 更新设置
            this.ItemDisplayLogoCustom.Tag = @"PCL\Logo.png";
            Reload();

            // 非重复加载部分
            if (IsLoad)
                return;
            IsLoad = true;
            this.PanDisplay.TriggerForceResize();

        }

        public PCL.MyListItem ItemVersion;
        /// <summary>
    /// 确保当前页面上的信息已正确显示。
    /// </summary>
        private void Reload()
        {
            PCL.ModAnimation.AniControlEnabled += 1;

            var instance = PageInstanceLeft.Instance;
            // 刷新设置项目
            this.ComboDisplayType.SelectedIndex = Config.Instance.CardType(instance.Path);
            this.BtnDisplayStar.Text = instance.IsStar ? "从收藏夹中移除" : "加入收藏夹";
            this.BtnFolderMods.Visibility = instance.Modable ? Visibility.Visible : Visibility.Collapsed;
            // 刷新实例显示
            this.PanDisplayItem.Children.Clear();
            ItemVersion = PageSelectRight.McVersionListItem(instance);
            ItemVersion.IsHitTestVisible = false;
            this.PanDisplayItem.Children.Add(ItemVersion);
            PCL.ModMain.FrmMain.PageNameRefresh();
            // 刷新实例信息
            GetInstanceInfo();
            // 刷新实例图标
            this.ComboDisplayLogo.SelectedIndex = 0;
            string Logo = Config.Instance.LogoPath(instance.Path);
            bool LogoCustom = Config.Instance.IsLogoCustom(instance.Path);
            if (LogoCustom)
            {
                foreach (PCL.MyComboBoxItem Selection in this.ComboDisplayLogo.Items)
                {
                    if (Conversions.ToBoolean(Operators.ConditionalCompareObjectEqual(Selection.Tag, Logo, false)) || Conversions.ToBoolean(Operators.ConditionalCompareObjectEqual(Selection.Tag, @"PCL\Logo.png", false)) && Logo.EndsWith(@"PCL\Logo.png"))
                    {
                        this.ComboDisplayLogo.SelectedItem = Selection;
                        break;
                    }
                }
            }

            PCL.ModAnimation.AniControlEnabled -= 1;
        }

        private PCL.ModLoader.LoaderCombo<int> InstanceInfoLoader;
        private MyCompItem ModpackCompItem;
        private void GetInstanceInfo()
        {
            ModpackCompItem = null;
            PCL.ModBase.RunInUi(() =>
                {
                    this.PanInfo.Children.Clear();
                    this.PanInfo.Children.Add(new PCL.MyLoading() { Text = "正在获取信息", Margin = new Thickness(0d, 0d, 0d, 10d) });
                });
            var loaders = new List<PCL.ModLoader.LoaderBase>();
            loaders.Add(new PCL.ModLoader.LoaderTask<int, int>("获取可能的整合包信息", () =>
                {
                    ;
                    if (!string.IsNullOrWhiteSpace(modpackId))
                    {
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
                                                                                                                          Dim compProjects = Global.PCL.ModComp.CompRequest.GetCompProjectsByIds(New Global.System.Collections.Generic.List(Of String) From {Config.Instance.ModpackId(Global.PCL.PageInstanceLeft.Instance.Path)})

                                             */
                        if (!(compProjects.Count == 0))
                        {
                            PCL.ModBase.RunInUi(() =>
                            {
                                ModpackCompItem = compProjects.First().ToCompItem(false, false);
                                ModpackCompItem.Tag = compProjects.First();
                            });
                        }
                    }
                })
            {
                Block = true
            });
            loaders.Add(new PCL.ModLoader.LoaderTask<int, int>("获取实例信息", () => PCL.ModBase.RunInUi(() =>
{
;
;
;
;
if (launchCount == 0)
{
items.Add(new PCL.MyListItem() { Title = "启动次数", Info = "从未启动", Logo = "pack://application:,,,/images/Blocks/RedstoneLampOff.png" });
}
else
{
items.Add(new PCL.MyListItem() { Title = "启动次数", Info = "已启动 " + Config.Instance.LaunchCount(instance.Path).ToString() + " 次", Logo = "pack://application:,,,/images/Blocks/RedstoneLampOn.png" });
}
if (!string.IsNullOrWhiteSpace(Config.Instance.ModpackVersion(instance.Path)))
items.Add(new PCL.MyListItem() { Title = "整合包版本", Info = Config.Instance.ModpackVersion(instance.Path), Logo = "pack://application:,,,/images/Blocks/CommandBlock.png" });
items.Add(new PCL.MyListItem() { Title = "Minecraft", Info = instanceInfo.McName, Logo = "pack://application:,,,/images/Blocks/Grass.png" });
if (instanceInfo.HasForge)
items.Add(new PCL.MyListItem() { Title = "Forge", Info = instanceInfo.ForgeVersion, Logo = "pack://application:,,,/images/Blocks/Anvil.png" });
if (instanceInfo.HasNeoForge)
items.Add(new PCL.MyListItem() { Title = "NeoForge", Info = instanceInfo.NeoForgeVersion, Logo = "pack://application:,,,/images/Blocks/NeoForge.png" });
if (instanceInfo.HasCleanroom)
items.Add(new PCL.MyListItem() { Title = "Cleanroom", Info = instanceInfo.CleanroomVersion, Logo = "pack://application:,,,/images/Blocks/Cleanroom.png" });
if (instanceInfo.HasFabric)
items.Add(new PCL.MyListItem() { Title = "Fabric", Info = instanceInfo.FabricVersion, Logo = "pack://application:,,,/images/Blocks/Fabric.png" });
if (instanceInfo.HasQuilt)
items.Add(new PCL.MyListItem() { Title = "Quilt", Info = instanceInfo.QuiltVersion, Logo = "pack://application:,,,/images/Blocks/Quilt.png" });
if (instanceInfo.HasOptiFine)
items.Add(new PCL.MyListItem() { Title = "OptiFine", Info = instanceInfo.OptiFineVersion, Logo = "pack://application:,,,/images/Blocks/GrassPath.png" });
if (instanceInfo.HasLiteLoader)
items.Add(new PCL.MyListItem() { Title = "LiteLoader", Info = "已安装", Logo = "pack://application:,,,/images/Blocks/Egg.png" });
if (instanceInfo.HasLegacyFabric)
items.Add(new PCL.MyListItem() { Title = "Legacy Fabric", Info = instanceInfo.LegacyFabricVersion, Logo = "pack://application:,,,/images/Blocks/Fabric.png" });
if (instanceInfo.HasLabyMod)
items.Add(new PCL.MyListItem() { Title = "LabyMod", Info = instanceInfo.LabyModVersion, Logo = "pack://application:,,,/images/Blocks/LabyMod.png" });
;
foreach (var item in items)
{
wrapPanel.Children.Add(item);
wrapPanel.Children.Add(new TextBlock() { Width = 2d });
}
this.PanInfo.Children.Clear();
if (ModpackCompItem is not null)
{
this.PanInfo.Children.Add(ModpackCompItem);
this.PanInfo.Children.Add(new TextBlock());
}
this.PanInfo.Children.Add(wrapPanel);
})));
            InstanceInfoLoader = new PCL.ModLoader.LoaderCombo<int>("Instance Info Loader", (IEnumerable<PCL.ModLoader.LoaderBase>)loaders) { Show = false };
            InstanceInfoLoader.Start();
        }

        #region 卡片：个性化

        // 实例分类
        private void ComboDisplayType_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!(IsLoad && PCL.ModAnimation.AniControlEnabled == 0))
                return;
            if (this.ComboDisplayType.SelectedIndex != 1)
            {
                // 改为不隐藏
                try
                {
                    // 若设置分类为可安装 Mod，则显示正常的 Mod 管理页面
                    Config.Instance.CardType(PageInstanceLeft.Instance.Path) = this.ComboDisplayType.SelectedIndex;
                    PageInstanceLeft.Instance.DisplayType = (PCL.ModMinecraft.McInstanceCardType)Conversions.ToInteger(Config.Instance.CardType(PageInstanceLeft.Instance.Path));
                    PCL.ModMain.FrmInstanceLeft.RefreshModDisabled();

                    PCL.ModBase.WriteIni(PCL.ModMinecraft.PathMcFolder + "PCL.ini", "InstanceCache", ""); // 要求刷新缓存
                    PCL.ModLoader.LoaderFolderRun(PCL.ModMinecraft.McInstanceListLoader, PCL.ModMinecraft.PathMcFolder, PCL.ModLoader.LoaderFolderRunType.ForceRun, MaxDepth: 1, ExtraPath: @"versions\");
                }
                catch (Exception ex)
                {
                    PCL.ModBase.Log(ex, "修改实例分类失败（" + PageInstanceLeft.Instance.Name + "）", PCL.ModBase.LogLevel.Feedback);
                }
                Reload(); // 更新 “打开 Mod 文件夹” 按钮
            }
            else
            {
                // 改为隐藏
                try
                {
                    if (Conversions.ToBoolean(!PCL.ModBase.Setup.Get("HintHide")))
                    {
                        if (PCL.ModMain.MyMsgBox("确认要从实例列表中隐藏该实例吗？隐藏该实例后，它将不再出现于 PCL 显示的实例列表中。" + Constants.vbCrLf + "此后，在实例列表页面按下 F11 才可以查看被隐藏的实例。", "隐藏实例提示", Button2: "取消") != 1)
                        {
                            this.ComboDisplayType.SelectedIndex = 0;
                            return;
                        }
                        PCL.ModBase.Setup.Set("HintHide", true);
                    }
                    Config.Instance.CardType(PageInstanceLeft.Instance.Path) = (int)PCL.ModMinecraft.McInstanceCardType.Hidden;
                    PCL.ModBase.WriteIni(PCL.ModMinecraft.PathMcFolder + "PCL.ini", "InstanceCache", ""); // 要求刷新缓存
                    PCL.ModLoader.LoaderFolderRun(PCL.ModMinecraft.McInstanceListLoader, PCL.ModMinecraft.PathMcFolder, PCL.ModLoader.LoaderFolderRunType.ForceRun, MaxDepth: 1, ExtraPath: @"versions\");
                }
                catch (Exception ex)
                {
                    PCL.ModBase.Log(ex, "隐藏实例 " + PageInstanceLeft.Instance.Name + " 失败", PCL.ModBase.LogLevel.Feedback);
                }
            }
        }

        // 更改描述
        private void BtnDisplayDesc_Click(object sender, EventArgs e)
        {
            try
            {
                string OldInfo = Config.Instance.CustomInfo(PageInstanceLeft.Instance.Path);
                string NewInfo = PCL.ModMain.MyMsgBoxInput("更改描述", "修改实例的描述文本，留空则使用 PCL 的默认描述。", OldInfo, new System.Collections.ObjectModel.Collection<PCL.ValidateType>(), "默认描述");
                if (NewInfo is not null && (OldInfo ?? "") != (NewInfo ?? ""))
                    Config.Instance.CustomInfo(PageInstanceLeft.Instance.Path) = NewInfo;
                PageInstanceLeft.Instance = new PCL.ModMinecraft.McInstance(PageInstanceLeft.Instance.Name).Load();
                Reload();
                PCL.ModLoader.LoaderFolderRun(PCL.ModMinecraft.McInstanceListLoader, PCL.ModMinecraft.PathMcFolder, PCL.ModLoader.LoaderFolderRunType.ForceRun, MaxDepth: 1, ExtraPath: @"versions\");
            }
            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "实例 " + PageInstanceLeft.Instance.Name + " 描述更改失败", PCL.ModBase.LogLevel.Msgbox);
            }
        }

        // 重命名实例
        private void BtnDisplayRename_Click(object sender, EventArgs e)
        {
            try
            {
                // 确认输入的新名称
                string OldName = PageInstanceLeft.Instance.Name;
                string OldPath = PageInstanceLeft.Instance.Path;
                // 修改此部分的同时修改快速安装的实例名检测*
                string NewName = PCL.ModMain.MyMsgBoxInput("重命名实例", "", OldName, new System.Collections.ObjectModel.Collection<PCL.ValidateType>() { new PCL.ValidateFolderName(PCL.ModMinecraft.PathMcFolder + "versions", IgnoreCase: false) });
                if (string.IsNullOrWhiteSpace(NewName))
                    return;
                string NewPath = PCL.ModMinecraft.PathMcFolder + @"versions\" + NewName + @"\";
                // 获取临时中间名，以防止仅修改大小写的重命名失败
                string TempName = NewName + "_temp";
                string TempPath = PCL.ModMinecraft.PathMcFolder + @"versions\" + TempName + @"\";
                bool IsCaseChangedOnly = (NewName.ToLower() ?? "") == (OldName.ToLower() ?? "");
                // 重新加载实例 Json 信息，避免 HMCL 项被合并
                JObject JsonObject;
                try
                {
                    JsonObject = (JObject)PCL.ModBase.GetJson(PCL.ModBase.ReadFile(PageInstanceLeft.Instance.Path + PageInstanceLeft.Instance.Name + ".json"));
                }
                catch (Exception ex)
                {
                    PCL.ModBase.Log(ex, "重命名读取 Json 时失败");
                    JsonObject = PageInstanceLeft.Instance.JsonObject;
                }
                // 重命名主文件夹
                Microsoft.VisualBasic.FileIO.FileSystem.RenameDirectory(OldPath, TempName);
                Microsoft.VisualBasic.FileIO.FileSystem.RenameDirectory(TempPath, NewName);
                // 清理 ini 缓存
                PCL.ModBase.IniClearCache(PageInstanceLeft.Instance.PathIndie + "options.txt");
                // 重命名 Jar 文件与 natives 文件夹
                // 不能进行遍历重命名，否则在实例名很短的时候容易误伤其他文件（Meloong-Git/#6443）
                if (Directory.Exists($"{NewPath}{OldName}-natives"))
                {
                    if (IsCaseChangedOnly)
                    {
                        Microsoft.VisualBasic.FileIO.FileSystem.RenameDirectory($"{NewPath}{OldName}-natives", $"{OldName}natives_temp");
                        Microsoft.VisualBasic.FileIO.FileSystem.RenameDirectory($"{NewPath}{OldName}-natives_temp", $"{NewName}-natives");
                    }
                    else
                    {
                        PCL.ModBase.DeleteDirectory($"{NewPath}{NewName}-natives");
                        Microsoft.VisualBasic.FileIO.FileSystem.RenameDirectory($"{NewPath}{OldName}-natives", $"{NewName}-natives");
                    }
                }
                if (File.Exists($"{NewPath}{OldName}.jar"))
                {
                    if (IsCaseChangedOnly)
                    {
                        Microsoft.VisualBasic.FileIO.FileSystem.RenameFile($"{NewPath}{OldName}.jar", $"{OldName}_temp.jar");
                        Microsoft.VisualBasic.FileIO.FileSystem.RenameFile($"{NewPath}{OldName}_temp.jar", $"{NewName}.jar");
                    }
                    else
                    {
                        File.Delete($"{NewPath}{NewName}.jar");
                        Microsoft.VisualBasic.FileIO.FileSystem.RenameFile($"{NewPath}{OldName}.jar", $"{NewName}.jar");
                    }
                }
                // 替换实例设置文件中的路径
                if (File.Exists(NewPath + @"PCL\Setup.ini"))
                {
                    PCL.ModBase.WriteFile(NewPath + @"PCL\Setup.ini", PCL.ModBase.ReadFile(NewPath + @"PCL\Setup.ini").Replace(OldPath, NewPath));
                }
                // 更改已选中的实例
                if ((PCL.ModBase.ReadIni(PCL.ModMinecraft.PathMcFolder + "PCL.ini", "Version") ?? "") == (OldName ?? ""))
                {
                    PCL.ModBase.WriteIni(PCL.ModMinecraft.PathMcFolder + "PCL.ini", "Version", NewName);
                }
                // 写入实例 Json
                try
                {
                    JsonObject["id"] = NewName;
                    PCL.ModBase.WriteFile(NewPath + NewName + ".json", JsonObject.ToString());
                }
                catch (Exception ex)
                {
                    PCL.ModBase.Log(ex, "重命名实例 Json 失败");
                }
                // 刷新与提示
                PCL.ModMain.Hint("重命名成功！", PCL.ModMain.HintType.Finish);
                PageInstanceLeft.Instance = new PCL.ModMinecraft.McInstance(NewName).Load();
                if (!(PCL.ModMinecraft.McInstanceCurrent == null) && PCL.ModMinecraft.McInstanceCurrent.Equals(PageInstanceLeft.Instance))
                    PCL.ModBase.WriteIni(PCL.ModMinecraft.PathMcFolder + "PCL.ini", "Version", NewName);
                Reload();
                PCL.ModLoader.LoaderFolderRun(PCL.ModMinecraft.McInstanceListLoader, PCL.ModMinecraft.PathMcFolder, PCL.ModLoader.LoaderFolderRunType.ForceRun, MaxDepth: 1, ExtraPath: @"versions\");
            }
            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "重命名实例失败", PCL.ModBase.LogLevel.Msgbox);
            }
        }

        // 实例图标
        private void ComboDisplayLogo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!(IsLoad && PCL.ModAnimation.AniControlEnabled == 0))
                return;
            // 选择 自定义 时修改图片
            try
            {
                if (object.ReferenceEquals(this.ComboDisplayLogo.SelectedItem, this.ItemDisplayLogoCustom))
                {
                    string FileName = SystemDialogs.SelectFile("常用图片文件(*.png;*.jpg;*.gif)|*.png;*.jpg;*.gif", "选择图片");
                    if (string.IsNullOrEmpty(FileName))
                    {
                        Reload(); // 还原选项
                        return;
                    }
                    PCL.ModBase.CopyFile(FileName, PageInstanceLeft.Instance.Path + @"PCL\Logo.png");
                }
                else
                {
                    File.Delete(PageInstanceLeft.Instance.Path + @"PCL\Logo.png");
                }
            }
            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "更改自定义实例图标失败（" + PageInstanceLeft.Instance.Name + "）", PCL.ModBase.LogLevel.Feedback);
            }
            // 进行更改
            try
            {
                string NewLogo = Conversions.ToString(((dynamic)this.ComboDisplayLogo.SelectedItem).Tag);
                Config.Instance.LogoPath(PageInstanceLeft.Instance.Path) = NewLogo;
                Config.Instance.IsLogoCustom(PageInstanceLeft.Instance.Path) = !string.IsNullOrEmpty(NewLogo);
                // 刷新显示
                PCL.ModBase.WriteIni(PCL.ModMinecraft.PathMcFolder + "PCL.ini", "InstanceCache", ""); // 要求刷新缓存
                PageInstanceLeft.Instance = new PCL.ModMinecraft.McInstance(PageInstanceLeft.Instance.Name).Load();
                Reload();
                PCL.ModLoader.LoaderFolderRun(PCL.ModMinecraft.McInstanceListLoader, PCL.ModMinecraft.PathMcFolder, PCL.ModLoader.LoaderFolderRunType.ForceRun, MaxDepth: 1, ExtraPath: @"versions\");
            }
            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "更改实例图标失败（" + PageInstanceLeft.Instance.Name + "）", PCL.ModBase.LogLevel.Feedback);
            }
        }

        // 收藏夹
        private void BtnDisplayStar_Click(object sender, EventArgs e)
        {
            try
            {
                Config.Instance.Starred(PageInstanceLeft.Instance.Path) = !PageInstanceLeft.Instance.IsStar;
                PageInstanceLeft.Instance = new PCL.ModMinecraft.McInstance(PageInstanceLeft.Instance.Name).Load();
                Reload();
                PCL.ModMinecraft.McInstanceListForceRefresh = true;
                PCL.ModLoader.LoaderFolderRun(PCL.ModMinecraft.McInstanceListLoader, PCL.ModMinecraft.PathMcFolder, PCL.ModLoader.LoaderFolderRunType.ForceRun, MaxDepth: 1, ExtraPath: @"versions\");
            }
            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "实例 " + PageInstanceLeft.Instance.Name + " 收藏状态更改失败", PCL.ModBase.LogLevel.Msgbox);
            }
        }

        #endregion

        #region 卡片：快捷方式

        // 实例文件夹
        private void BtnFolderVersion_Click()
        {
            OpenVersionFolder(PageInstanceLeft.Instance);
        }
        public static void OpenVersionFolder(PCL.ModMinecraft.McInstance Version)
        {
            PCL.ModBase.OpenExplorer(Version.Path);
        }

        // 存档文件夹
        private void BtnFolderSaves_Click()
        {
            string FolderPath = PageInstanceLeft.Instance.PathIndie + @"saves\";
            Directory.CreateDirectory(FolderPath);
            PCL.ModBase.OpenExplorer(FolderPath);
        }

        // Mod 文件夹
        private void BtnFolderMods_Click()
        {
            string FolderPath = PageInstanceLeft.Instance.PathIndie + @"mods\";
            Directory.CreateDirectory(FolderPath);
            PCL.ModBase.OpenExplorer(FolderPath);
        }

        #endregion

        #region 卡片：管理

        // 导出启动脚本
        private void BtnManageScript_Click()
        {
            try
            {
                // 弹窗要求指定脚本的保存位置
                string SavePath = SystemDialogs.SelectSaveFile("选择脚本保存位置", "启动 " + PageInstanceLeft.Instance.Name + ".bat", "批处理文件(*.bat)|*.bat");
                if (string.IsNullOrEmpty(SavePath))
                    return;
                // 检查中断（等玩家选完弹窗指不定任务就结束了呢……）
                if (PCL.ModLaunch.McLaunchLoader.State == PCL.ModBase.LoadState.Loading)
                {
                    PCL.ModMain.Hint("请在当前启动任务结束后再试！", PCL.ModMain.HintType.Critical);
                    return;
                }
                // 生成脚本
                if (PCL.ModLaunch.McLaunchStart(new PCL.ModLaunch.McLaunchOptions() { SaveBatch = SavePath, Version = PageInstanceLeft.Instance }))
                {
                    if (PCL.ModProfile.SelectedProfile.Type == PCL.ModLaunch.McLoginType.Legacy)
                    {
                        PCL.ModMain.Hint("正在导出启动脚本……");
                    }
                    else
                    {
                        PCL.ModMain.Hint("正在导出启动脚本……（注意，使用脚本启动可能会导致登录失效！）");
                    }
                }
            }
            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "导出启动脚本失败（" + PageInstanceLeft.Instance.Name + "）", PCL.ModBase.LogLevel.Msgbox);
            }
        }

        // 补全文件
        private void BtnManageCheck_Click(object sender, EventArgs e)
        {
            try
            {
                // 忽略文件检查提示
                if (Conversions.ToBoolean(PCL.ModMinecraft.ShouldIgnoreFileCheck(PageInstanceLeft.Instance)))
                {
                    PCL.ModMain.Hint("请先关闭 [实例设置 → 设置 → 高级启动选项 → 关闭文件校验]，然后再尝试补全文件！", PCL.ModMain.HintType.Info);
                    return;
                }
                // 重复任务检查
                foreach (var OngoingLoader in PCL.ModLoader.LoaderTaskbar)
                {
                    if ((OngoingLoader.Name ?? "") != (PageInstanceLeft.Instance.Name + " 文件补全" ?? ""))
                        continue;
                    PCL.ModMain.Hint("正在处理中，请稍候！", PCL.ModMain.HintType.Critical);
                    return;
                }
                // 启动
                var Loader = new PCL.ModLoader.LoaderCombo<string>(PageInstanceLeft.Instance.Name + " 文件补全", (IEnumerable<PCL.ModLoader.LoaderBase>)PCL.ModDownload.DlClientFix(PageInstanceLeft.Instance, true, PCL.ModDownload.AssetsIndexExistsBehaviour.AlwaysDownload));
                Loader.OnStateChanged = new Action(() => { switch (Loader.State) { case PCL.ModBase.LoadState.Finished: { PCL.ModMain.Hint(Loader.Name + "成功！", PCL.ModMain.HintType.Finish); break; } case PCL.ModBase.LoadState.Failed: { PCL.ModMain.Hint(Loader.Name + "失败：" + Loader.Error.Message, PCL.ModMain.HintType.Critical); break; } case PCL.ModBase.LoadState.Aborted: { PCL.ModMain.Hint(Loader.Name + "已取消！", PCL.ModMain.HintType.Info); break; } } });
                Loader.Start(PageInstanceLeft.Instance.Name);
                PCL.ModLoader.LoaderTaskbarAdd(Loader);
                PCL.ModMain.FrmMain.BtnExtraDownload.ShowRefresh();
                PCL.ModMain.FrmMain.BtnExtraDownload.Ribble();
            }
            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "尝试补全文件失败（" + PageInstanceLeft.Instance.Name + "）", PCL.ModBase.LogLevel.Msgbox);
            }
        }

        // 重置
        private void BtnManageRestore_Click(object sender, EventArgs e)
        {
            try
            {
                var CurrentVersion = PageInstanceLeft.Instance.Version;
                if (!(CurrentVersion.McCodeMain == 99) && PCL.ModMinecraft.VersionSortInteger(CurrentVersion.McName, "1.5.2") == -1 && CurrentVersion.HasForge)
                {
                    PCL.ModMain.Hint("该实例暂不支持重置！", PCL.ModMain.HintType.Info);
                    return;
                }
                // 确认操作
                if (PCL.ModMain.MyMsgBox("你确定要重置实例 " + PageInstanceLeft.Instance.Name + " 吗？" + Constants.vbCrLf + "PCL 将会尝试重新从互联网获取此实例的资源文件信息，并重新执行自动安装。", "实例重置确认", "确认", "取消") == 2)
                    return;

                // 备份实例核心文件
                PCL.ModBase.CopyFile(PageInstanceLeft.Instance.Path + PageInstanceLeft.Instance.Name + ".json", PageInstanceLeft.Instance.Path + @"PCLInstallBackups\" + PageInstanceLeft.Instance.Name + ".json");
                PCL.ModBase.CopyFile(PageInstanceLeft.Instance.Path + PageInstanceLeft.Instance.Name + ".jar", PageInstanceLeft.Instance.Path + @"PCLInstallBackups\" + PageInstanceLeft.Instance.Name + ".jar");
                // 提交安装申请
                var Request = new ModDownloadLib.McInstallRequest()
                {
                    TargetInstanceName = PageInstanceLeft.Instance.Name,
                    TargetInstanceFolder = $@"{PCL.ModMinecraft.PathMcFolder}versions\{PageInstanceLeft.Instance.Name}\",
                    MinecraftName = CurrentVersion.McName,
                    OptiFineEntry = CurrentVersion.HasOptiFine ? new PCL.ModDownload.DlOptiFineListEntry() { Inherit = CurrentVersion.McName, NameDisplay = CurrentVersion.McName + " " + CurrentVersion.OptiFineVersion } : (PCL.ModDownload.DlOptiFineListEntry)null,
                    ForgeEntry = CurrentVersion.HasForge ? new PCL.ModDownload.DlForgeVersionEntry(CurrentVersion.ForgeVersion, (string)null, Inherit: CurrentVersion.McName) { Category = "installer" } : (PCL.ModDownload.DlForgeVersionEntry)null,
                    ForgeVersion = CurrentVersion.HasForge ? CurrentVersion.ForgeVersion : (string)null,
                    NeoForgeVersion = CurrentVersion.HasNeoForge ? CurrentVersion.NeoForgeVersion : (string)null,
                    CleanroomVersion = CurrentVersion.HasCleanroom ? CurrentVersion.CleanroomVersion : (string)null,
                    FabricVersion = CurrentVersion.HasFabric ? CurrentVersion.FabricVersion : (string)null,
                    QuiltVersion = CurrentVersion.HasQuilt ? CurrentVersion.QuiltVersion : (string)null,
                    LiteLoaderEntry = CurrentVersion.HasLiteLoader ? new PCL.ModDownload.DlLiteLoaderListEntry() { Inherit = CurrentVersion.McName } : (PCL.ModDownload.DlLiteLoaderListEntry)null,
                    LegacyFabricVersion = CurrentVersion.HasLegacyFabric ? CurrentVersion.LegacyFabricVersion : (string)null
                };
                // .MinecraftJson = CurrentVersion.McName,
                if (!ModDownloadLib.McInstall(Request, "重置"))
                    return;
                PCL.ModMain.FrmMain.PageChange(new PCL.FormMain.PageStackData() { Page = PCL.FormMain.PageType.Launch });
            }
            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "重置实例 " + PageInstanceLeft.Instance.Name + " 失败", PCL.ModBase.LogLevel.Msgbox);
            }
        }

        // 测试游戏
        private void BtnManageTest_Click(object sender, MouseButtonEventArgs e)
        {
            try
            {
                PCL.ModLaunch.McLaunchStart(new PCL.ModLaunch.McLaunchOptions() { Version = PageInstanceLeft.Instance, Test = true });
                PCL.ModMain.FrmMain.PageChange((PCL.FormMain.PageStackData)PCL.FormMain.PageType.Launch);
            }
            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "测试游戏失败", PCL.ModBase.LogLevel.Feedback);
            }
        }

        // 删除实例
        // 修改此代码时，同时修改 PageSelectRight 中的代码
        private void BtnManageDelete_Click(object sender, EventArgs e)
        {
            try
            {
                bool IsShiftPressed = Keyboard.IsKeyDown(Key.LeftShift) || Keyboard.IsKeyDown(Key.RightShift);
                bool IsHintIndie = PageInstanceLeft.Instance.State != PCL.ModMinecraft.McInstanceState.Error && (PageInstanceLeft.Instance.PathIndie ?? "") != (PCL.ModMinecraft.PathMcFolder ?? "");
                switch (PCL.ModMain.MyMsgBox($"你确定要{(IsShiftPressed ? "永久" : "")}删除实例 {PageInstanceLeft.Instance.Name} 吗？" + (IsHintIndie ? Constants.vbCrLf + "由于该实例开启了版本隔离，删除时该实例对应的存档、资源包、Mod 等文件也将被一并删除！" : ""), "实例删除确认", Button2: "取消", IsWarn: IsHintIndie || IsShiftPressed))
                {
                    case 1:
                        {
                            PCL.ModBase.IniClearCache(PageInstanceLeft.Instance.PathIndie + "options.txt");
                            if (IsShiftPressed)
                            {
                                PCL.ModBase.DeleteDirectory(PageInstanceLeft.Instance.Path);
                                PCL.ModMain.Hint("实例 " + PageInstanceLeft.Instance.Name + " 已永久删除！", PCL.ModMain.HintType.Finish);
                            }
                            else
                            {
                                Microsoft.VisualBasic.FileIO.FileSystem.DeleteDirectory(PageInstanceLeft.Instance.Path, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin);
                                PCL.ModMain.Hint("实例 " + PageInstanceLeft.Instance.Name + " 已删除到回收站！", PCL.ModMain.HintType.Finish);
                            }

                            break;
                        }
                    case 2:
                        {
                            return;
                        }
                }
                PCL.ModLoader.LoaderFolderRun(PCL.ModMinecraft.McInstanceListLoader, PCL.ModMinecraft.PathMcFolder, PCL.ModLoader.LoaderFolderRunType.ForceRun, MaxDepth: 1, ExtraPath: @"versions\");
                PCL.ModMain.FrmMain.PageBack();
            }
            catch (OperationCanceledException ex)
            {
                PCL.ModBase.Log(ex, "删除实例 " + PageInstanceLeft.Instance.Name + " 被主动取消");
            }
            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "删除实例 " + PageInstanceLeft.Instance.Name + " 失败", PCL.ModBase.LogLevel.Msgbox);
            }
        }

        // 修补核心
        private void BtnManagePatch_Click(object sender, EventArgs e)
        {
            switch (PCL.ModMain.MyMsgBox($"你确定要对 {PageInstanceLeft.Instance.Name} 的核心文件进行修补吗？ {Constants.vbCrLf}修补游戏核心可能导致游戏崩溃等问题。{Constants.vbCrLf}在修补核心后，文件校验会自动关闭。", Title: "修补提示", Button2: "取消"))
            {
                case 1:
                    {
                        string UserInput = SystemDialogs.SelectFile("压缩文件(*.jar;*.zip)|*.jar;*.zip", "选择用于修补核心的文件");
                        if (UserInput is null | string.IsNullOrWhiteSpace(UserInput))
                            return;
                        PCL.ModMain.Hint("正在修补游戏核心，这可能需要一段时间");
                        PCL.ModBase.RunInNewThread(() =>
            {
                ;
                Core.AddToCore(UserInput);
                PCL.ModMain.Hint("修补游戏核心成功", PCL.ModMain.HintType.Finish);
                PCL.ModBase.Setup.Set(default
#error Cannot convert LiteralExpressionSyntax - see comment for details
                                   /* Cannot convert LiteralExpressionSyntax, System.ArgumentOutOfRangeException: 长度不能小于 0。
                                   参数名: length
                                      在 System.String.Substring(Int32 startIndex, Int32 length)
                                      在 ICSharpCode.CodeConverter.CSharp.LiteralConversions.GetQuotedStringTextForUser(String textForUser, String valueTextForCompiler)
                                      在 ICSharpCode.CodeConverter.CSharp.LiteralConversions.GetLiteralExpression(Object value, String textForUser, ITypeSymbol convertedType)
                                      在 ICSharpCode.CodeConverter.CSharp.ExpressionNodeVisitor.<VisitLiteralExpression>d__43.MoveNext()
                                   --- 引发异常的上一位置中堆栈跟踪的末尾 ---
                                      在 System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw()
                                      在 ICSharpCode.CodeConverter.CSharp.CommentConvertingVisitorWrapper.<ConvertHandledAsync>d__12`1.MoveNext()

                                   Input:
                                   “VersionAdvanceAssetsV2"
                                    */
                                   , true, instance: PageInstanceLeft.Instance);
            });
                        break;
                    }
                case 2:
                    {
                        return;
                    }
            }
        }

        #endregion

    }
}