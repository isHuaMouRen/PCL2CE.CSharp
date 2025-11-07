using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.VisualBasic.CompilerServices;
using Newtonsoft.Json.Linq;

namespace PCL
{

    public partial class MySkin
    {

        // 事件
        public event ClickEventHandler Click;

        public delegate void ClickEventHandler(object sender, MouseButtonEventArgs e);

        // 皮肤储存
        private string _Address;
        public string Address
        {
            get
            {
                return _Address;
            }
            set
            {
                _Address = value;
                this.ToolTip = string.IsNullOrEmpty(_Address) ? "加载中" : "点击更换皮肤（右键查看更多选项）";
            }
        }
        public PCL.ModLoader.LoaderTask<PCL.ModBase.EqualableList<string>, string> Loader;

        public MySkin()
        {
            this.MouseEnter += PanSkin_MouseEnter;
            this.MouseLeave += PanSkin_MouseLeave;
            this.MouseLeftButtonDown += PanSkin_MouseLeftButtonDown;
            this.MouseLeftButtonUp += PanSkin_MouseLeftButtonUp;
        }

        // 控件动画
        private void PanSkin_MouseEnter(object sender, MouseEventArgs e)
        {
            PCL.ModAnimation.AniStart(PCL.ModAnimation.AaOpacity(this.ShadowSkin, 0.8d - this.ShadowSkin.Opacity, 200, 100), "Skin Shadow");
        }
        private void PanSkin_MouseLeave(object sender, MouseEventArgs e)
        {
            PCL.ModAnimation.AniStart(PCL.ModAnimation.AaOpacity(this.ShadowSkin, 0.2d - this.ShadowSkin.Opacity, 200), "Skin Shadow");
            IsSkinMouseDown = false;
            PCL.ModAnimation.AniStart(PCL.ModAnimation.AaScaleTransform(this, 1d - ((ScaleTransform)this.RenderTransform).ScaleX, 60, Ease: new PCL.ModAnimation.AniEaseOutFluent()), "Skin Scale");
        }

        // 点击
        private bool IsSkinMouseDown = false;
        private void PanSkin_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            IsSkinMouseDown = true;
            PCL.ModAnimation.AniStart(PCL.ModAnimation.AaScaleTransform(this, 0.9d - ((ScaleTransform)this.RenderTransform).ScaleX, 60, Ease: new PCL.ModAnimation.AniEaseOutFluent()), "Skin Scale");
        }
        private void PanSkin_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            PCL.ModAnimation.AniStart(PCL.ModAnimation.AaScaleTransform(this, 1d - ((ScaleTransform)this.RenderTransform).ScaleX, 60, Ease: new PCL.ModAnimation.AniEaseOutFluent()), "Skin Scale");
            if (IsSkinMouseDown)
            {
                IsSkinMouseDown = false;
                Click?.Invoke(sender, e);
            }
        }

        // 保存皮肤
        public void BtnSkinSave_Click()
        {
            Save(Loader);
        }
        public static void Save(PCL.ModLoader.LoaderTask<PCL.ModBase.EqualableList<string>, string> Loader)
        {
            string Address = Loader.Output;
            if (!(Loader.State == PCL.ModBase.LoadState.Finished))
            {
                PCL.ModMain.Hint("皮肤正在获取中，请稍候！", PCL.ModMain.HintType.Critical);
                if (!(Loader.State == PCL.ModBase.LoadState.Loading))
                    Loader.Start();
                return;
            }
            try
            {
                string FileAddress = SystemDialogs.SelectSaveFile("选取保存皮肤的位置", PCL.ModBase.GetFileNameFromPath(Address), "皮肤图片文件(*.png)|*.png");
                if (FileAddress.Contains(@"\"))
                {
                    File.Delete(FileAddress);
                    if (Address.StartsWith(PCL.ModBase.PathImage))
                    {
                        var Image = new PCL.MyBitmap(Address);
                        Image.Save(FileAddress);
                    }
                    else
                    {
                        PCL.ModBase.CopyFile(Address, FileAddress);
                    }
                    PCL.ModMain.Hint("皮肤保存成功！", PCL.ModMain.HintType.Finish);
                }
            }
            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "保存皮肤失败", PCL.ModBase.LogLevel.Hint);
            }
        }
        private void BtnSkinSave_Checked(PCL.MyMenuItem sender, RoutedEventArgs e)
        {
            sender.IsEnabled = string.IsNullOrEmpty(Address);
        }

        /// <summary>
    /// 载入皮肤。
    /// </summary>
        public void Load()
        {
            try
            {
                // 检查文件存在
                Address = Loader.Output;
                if (string.IsNullOrEmpty(Address))
                    throw new Exception("皮肤加载器 " + Loader.Name + " 没有输出");
                if (!Address.StartsWith(PCL.ModBase.PathImage) && !File.Exists(Address))
                    throw new FileNotFoundException("皮肤文件未找到", Address);
                // 加载
                PCL.MyBitmap Image;
                try
                {
                    Image = new PCL.MyBitmap(Address);
                }
                catch (Exception ex) // #2272
                {
                    PCL.ModBase.Log(ex, $"皮肤文件已损坏：{Address}", PCL.ModBase.LogLevel.Hint);
                    File.Delete(Address);
                    return;
                }
                this.ImgBack.Tag = Address;
                // 大小检查
                int Scale = (int)Math.Round((double)Image.Pic.Width / 64d);
                if (Image.Pic.Width < 32 || Image.Pic.Height < 32)
                {
                    this.ImgFore.Source = (ImageSource)null;
                    this.ImgBack.Source = (ImageSource)null;
                    throw new Exception("图片大小不足，长为 " + Image.Pic.Height + "，宽为 " + Image.Pic.Width);
                }
                PCL.MyBitmap SkinHead = (PCL.MyBitmap)null;
                // 头发层（附加层）
                if (Image.Pic.Width >= 64 && Image.Pic.Height >= 32)
                {
                    if ((int)Image.Pic.GetPixel(1, 1).A == 0 || (int)Image.Pic.GetPixel(Image.Pic.Width - 1, Image.Pic.Height - 1).A == 0 || (int)Image.Pic.GetPixel(Image.Pic.Width - 2, (int)Math.Round((double)Image.Pic.Height / 2d - 2d)).A == 0 || Image.Pic.GetPixel(1, 1) != Image.Pic.GetPixel(Scale * 41, Scale * 9) && Image.Pic.GetPixel(Image.Pic.Width - 1, Image.Pic.Height - 1) != Image.Pic.GetPixel(Scale * 41, Scale * 9) && Image.Pic.GetPixel(Image.Pic.Width - 2, (int)Math.Round((double)Image.Pic.Height / 2d - 2d)) != Image.Pic.GetPixel(Scale * 41, Scale * 9)) // 如果图片中有任何透明像素（避免纯色白底）
                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                           // 或是头部颜色和透明区均不一样
                    {
                        this.ImgFore.Source = Image.Clip(Scale * 40, Scale * 8, Scale * 8, Scale * 8);
                        SkinHead = Image.Clip(Scale * 40, Scale * 8, Scale * 8, Scale * 8);
                    }
                    else
                    {
                        this.ImgFore.Source = (ImageSource)null;
                    }
                }
                else
                {
                    this.ImgFore.Source = (ImageSource)null;
                }
                // 脸层
                this.ImgBack.Source = Image.Clip(Scale * 8, Scale * 8, Scale * 8, Scale * 8);
                // 用于显示档案列表头像的图片
                string SkinHeadId = Address.Between(new[] { Address.Contains("Images/Skins/") ? "Skins/" : @"Skin\" }[0], ".png");
                string CachePath = PCL.ModBase.PathTemp + $@"Cache\Skin\Head\{SkinHeadId}.png";
                PCL.ModProfile.SelectedProfile.SkinHeadId = SkinHeadId;
                PCL.ModProfile.SaveProfile();
                if (SkinHead is null)
                {
                    SkinHead.Pic = (Bitmap)this.ScaleToSize(Image.Clip(Scale * 8, Scale * 8, Scale * 8, Scale * 8), 48, 48);
                }
                else
                {
                    SkinHead = new PCL.MyBitmap() { Pic = new Bitmap(56, 56) };
                    var SkinHair = new PCL.MyBitmap() { Pic = (Bitmap)this.ScaleToSize(Image.Clip(Scale * 40, Scale * 8, Scale * 8, Scale * 8), 56, 56) };
                    var SkinFace = new PCL.MyBitmap() { Pic = (Bitmap)this.ScaleToSize(Image.Clip(Scale * 8, Scale * 8, Scale * 8, Scale * 8), 48, 48) };
                    for (int i = 0; i <= 47; i++)
                    {
                        for (int j = 0; j <= 47; j++)

                            SkinHead.Pic.SetPixel(i + 4, j + 4, SkinFace.Pic.GetPixel(i, j));
                    }
                    for (int i = 0; i <= 55; i++)
                    {
                        for (int j = 0; j <= 55; j++)
                        {
                            if ((int)SkinHair.Pic.GetPixel(i, j).A == 0)
                                continue;
                            SkinHead.Pic.SetPixel(i, j, SkinHair.Pic.GetPixel(i, j));
                        }
                    }
                }
                if (!Directory.Exists(PCL.ModBase.PathTemp + @"Cache\Skin\Head"))
                    Directory.CreateDirectory(PCL.ModBase.PathTemp + @"Cache\Skin\Head");
                if (!File.Exists(CachePath))
                    File.Create(CachePath).Close();
                SkinHead.Save(CachePath);
                PCL.ModBase.Log("[Skin] 载入头像成功：" + Loader.Name);
            }
            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "载入头像失败（" + (Address ?? "null") + "," + Loader.Name + "）", PCL.ModBase.LogLevel.Hint);
            }
        }
        private object ScaleToSize(Bitmap Bitmap, int Width, int Height)
        {
            var ScaledBitmap = new Bitmap(Width, Height);
            using (var g = Graphics.FromImage(ScaledBitmap))
            {
                g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.Half;
                g.DrawImage(Bitmap, 0, 0, Width, Height);
            }
            return ScaledBitmap;
        }
        /// <summary>
    /// 清空皮肤。
    /// </summary>
        public void Clear()
        {
            Address = "";
            this.ImgFore.Source = (ImageSource)null;
            this.ImgBack.Source = (ImageSource)null;
        }

        // 刷新缓存
        public void RefreshClick()
        {
            RefreshCache(Loader);
        }
        /// <summary>
    /// 刷新皮肤缓存。
    /// </summary>
        public static void RefreshCache(PCL.ModLoader.LoaderTask<PCL.ModBase.EqualableList<string>, string> sender = null)
        {
            bool HasLoaderRunning = false;
            foreach (var SkinLoader in PageLaunchLeft.SkinLoaders)
            {
                if (SkinLoader.State == PCL.ModBase.LoadState.Loading)
                {
                    HasLoaderRunning = true;
                    break;
                }
            }
            if (PCL.ModMain.FrmLaunchLeft is not null && HasLoaderRunning)
            {
                // 由于 Abort 不是实时的，暂时不会释放文件，会导致删除报错，故只能取消执行
                PCL.ModMain.Hint("有正在获取中的皮肤，请稍后再试！", PCL.ModMain.HintType.Info);
            }
            else
            {
                // 清空缓存
                // 刷新控件
                PCL.ModBase.RunInThread(() => { try { PCL.ModMain.Hint("正在刷新头像……"); PCL.ModBase.Log("[Skin] 正在清空皮肤缓存"); if (Directory.Exists(PCL.ModBase.PathTemp + @"Cache\Skin")) PCL.ModBase.DeleteDirectory(PCL.ModBase.PathTemp + @"Cache\Skin"); if (Directory.Exists(PCL.ModBase.PathTemp + @"Cache\Uuid")) PCL.ModBase.DeleteDirectory(PCL.ModBase.PathTemp + @"Cache\Uuid"); PCL.ModBase.IniClearCache(PCL.ModBase.PathTemp + @"Cache\Skin\IndexMs.ini"); PCL.ModBase.IniClearCache(PCL.ModBase.PathTemp + @"Cache\Skin\IndexAuth.ini"); PCL.ModBase.IniClearCache(PCL.ModBase.PathTemp + @"Cache\Uuid\Mojang.ini"); foreach (var SkinLoader in sender is not null ? (new[] { sender }) : (new[] { PageLaunchLeft.SkinLegacy, PageLaunchLeft.SkinMs })) SkinLoader.WaitForExit(IsForceRestart: true); PCL.ModMain.Hint("已刷新头像！", PCL.ModMain.HintType.Finish); } catch (Exception ex) { PCL.ModBase.Log(ex, "刷新皮肤缓存失败", PCL.ModBase.LogLevel.Msgbox); } });
            }
        }
        /// <summary>
    /// 在更换正版皮肤后，刷新正版皮肤。
    /// </summary>
    /// <param name="SkinAddress">新的正版皮肤完整地址。</param>
        public static void ReloadCache(string SkinAddress)
        {
            // 更新缓存
            // 刷新控件
            // 完成提示
            PCL.ModBase.RunInThread(() => { try { PCL.ModBase.WriteIni(PCL.ModBase.PathTemp + @"Cache\Skin\IndexMs.ini", PCL.ModProfile.SelectedProfile.Uuid, SkinAddress); PCL.ModBase.Log(string.Format("[Skin] 已写入皮肤地址缓存 {0} -> {1}", PCL.ModProfile.SelectedProfile.Uuid, SkinAddress)); foreach (var SkinLoader in new[] { PageLaunchLeft.SkinMs, PageLaunchLeft.SkinLegacy }) SkinLoader.WaitForExit(IsForceRestart: true); PCL.ModMain.Hint("更改皮肤成功！", PCL.ModMain.HintType.Finish); } catch (Exception ex) { PCL.ModBase.Log(ex, "更改正版皮肤后刷新皮肤失败", PCL.ModBase.LogLevel.Feedback); } });
        }

        // 披风
        public bool HasCape
        {
            get
            {
                return this.BtnSkinCape.Visibility == Visibility.Collapsed;
            }
            set
            {
                if (value)
                {
                    this.BtnSkinCape.Visibility = Visibility.Visible;
                }
                else
                {
                    this.BtnSkinCape.Visibility = Visibility.Collapsed;
                }
            }
        }
        private bool IsChanging = false;
        public void BtnSkinCape_Click()
        {
            // 检查条件，获取新披风
            if (IsChanging)
            {
                PCL.ModMain.Hint("正在更改披风中，请稍候！");
                return;
            }
            if (PCL.ModLaunch.McLoginMsLoader.State == PCL.ModBase.LoadState.Failed)
            {
                PCL.ModMain.Hint("登录失败，无法更改披风！", PCL.ModMain.HintType.Critical);
                return;
            }
            PCL.ModMain.Hint("正在获取披风列表，请稍候……");
            IsChanging = true;
            // 开始实际获取
            PCL.ModBase.RunInNewThread(() =>
        {
            try
            {
                // 获取登录信息
                if (PCL.ModLaunch.McLoginMsLoader.State != PCL.ModBase.LoadState.Finished)
                    PCL.ModLaunch.McLoginMsLoader.WaitForExit(PCL.ModProfile.GetLoginData());
                if (PCL.ModLaunch.McLoginMsLoader.State != PCL.ModBase.LoadState.Finished)
                {
                    PCL.ModMain.Hint("登录失败，无法更改披风！", PCL.ModMain.HintType.Critical);
                    return;
                }
                string AccessToken = PCL.ModLaunch.McLoginMsLoader.Output.AccessToken;
                string Uuid = PCL.ModLaunch.McLoginMsLoader.Output.Uuid;
                JObject SkinData = (JObject)PCL.ModBase.GetJson(PCL.ModLaunch.McLoginMsLoader.Output.ProfileJson);
                foreach (var itemSkin in SkinData["capes"])
                {
                    if (itemSkin["url"] is null)
                        continue;
                    string localFile = $@"{PCL.ModBase.PathTemp}Cache\Capes\{itemSkin["alias"]}.png";
                    string capeFrontFile = $@"{PCL.ModBase.PathTemp}Cache\Capes\{itemSkin["alias"]}-front.png";
                    if (File.Exists(localFile) && File.Exists(capeFrontFile))
                    {
                        itemSkin["url"] = capeFrontFile;
                        continue;
                    }
                    PCL.ModNet.NetDownloadByLoader(itemSkin["url"].ToString(), localFile);
                    var capeFrontRegion = new System.Drawing.Rectangle(1, 0, 11, 17);
                    var capeFront = new Bitmap(capeFrontRegion.Width, capeFrontRegion.Height);
                    var capeImage = System.Drawing.Image.FromFile(localFile);
                    var gra = Graphics.FromImage(capeFront);
                    gra.DrawImage(capeImage, capeFrontRegion, capeFrontRegion, GraphicsUnit.Pixel);
                    capeFront.Save(capeFrontFile);
                    itemSkin["url"] = capeFrontFile;
                }
                // 获取玩家的所有披风
                int? SelId = default;
                PCL.ModBase.RunInUiWait(() =>
        {
                    try
                    {
                        var CapeNames = new Dictionary<string, string>() { { "Migrator", "迁移者披风" }, { "MapMaker", "Realms 地图制作者披风" }, { "Moderator", "Mojira 管理员披风" }, { "Translator-Chinese", "Crowdin 中文翻译者披风" }, { "Translator", "Crowdin 翻译者披风" }, { "Cobalt", "Cobalt 披风" }, { "Vanilla", "原版披风" }, { "Minecon2011", "Minecon 2011 参与者披风" }, { "Minecon2012", "Minecon 2012 参与者披风" }, { "Minecon2013", "Minecon 2013 参与者披风" }, { "Minecon2015", "Minecon 2015 参与者披风" }, { "Minecon2016", "Minecon 2016 参与者披风" }, { "Cherry Blossom", "樱花披风" }, { "15th Anniversary", "15 周年纪念披风" }, { "Purple Heart", "紫色心形披风" }, { "Follower's", "追随者披风" }, { "MCC 15th Year", "MCC 15 周年披风" }, { "Minecraft Experience", "村民救援披风" }, { "Mojang Office", "Mojang 办公室披风" }, { "Home", "家园披风" }, { "Menace", "入侵披风" }, { "Yearn", "渴望披风" }, { "Common", "普通披风" }, { "Pan", "薄煎饼披风" }, { "Founder's", "创始人披风" }, { "Copper", "铜披风" } };
                        var SelectionControl = new List<PCL.IMyRadio>()
                        {
                                new PCL.MyListItem()
                                {
                            Title = "无披风",
                            Info = "Null"
                        }
                        };
                        foreach (var Cape in SkinData["capes"])
                        {
                            string CapeName = Cape["alias"].ToString();
                            if (CapeNames.ContainsKey(CapeName))
                                CapeName = CapeNames[CapeName];
                            var state = Cape["state"]; // 检测披风状态，若为 ACTIVE 则选中
                            bool active = state is not null & state.ToString().ToUpper().Equals("ACTIVE");
                            SelectionControl.Add(new PCL.MyListItem()
                            {
                                Title = CapeName,
                                Info = Cape["alias"].ToString(),
                                Checked = active,
                                Type = PCL.MyListItem.CheckType.RadioBox,
                                Logo = (string)Cape["url"],
                                LogoScale = 0.8d
                            });
                        }
                        SelId = PCL.ModMain.MyMsgBoxSelect(SelectionControl, "选择披风", "确定", "取消");
                    }
                    catch (Exception ex)
                    {
                        PCL.ModBase.Log(ex, "获取玩家皮肤列表失败", PCL.ModBase.LogLevel.Feedback);
                    }
                });
                if (SelId is null)
                    return;
                // 发送请求
                string Result = PCL.ModNet.NetRequestRetry("https://api.minecraftservices.com/minecraft/profile/capes/active", SelId.HasValue && SelId.Value == 0 ? "DELETE" : "PUT", SelId.HasValue && SelId.Value == 0 ? "" : new JObject(new JProperty("capeId", SkinData["capes"][SelId - 1]["id"])).ToString(0), "application/json", Headers: new Dictionary<string, string>() { { "Authorization", "Bearer " + AccessToken } });
                if (Result.Contains("\"errorMessage\""))
                {
                    PCL.ModMain.Hint(Conversions.ToString(Operators.ConcatenateObject("更改披风失败：", PCL.ModBase.GetJson(Result)("errorMessage"))), PCL.ModMain.HintType.Critical);
                    return;
                }
                else
                {
                    PCL.ModMain.Hint("更改披风成功！等待一段时间后将会生效……", PCL.ModMain.HintType.Finish);
                }
            }
            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "更改披风失败", PCL.ModBase.LogLevel.Hint);
            }
            finally
            {
                IsChanging = false;
            }
        }, "Cape Change");
        }

    }
}