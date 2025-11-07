using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Xml.Linq;
using fNbt;
using Microsoft.VisualBasic.CompilerServices;
using Newtonsoft.Json.Linq;

namespace PCL
{

    public partial class PageInstanceSavesInfo : PCL.IRefreshable
    {

        private XElement levelData;

        public PageInstanceSavesInfo()
        {
            this.Loaded += (_, __) => Init();
        }
        private void IRefreshable_Refresh()
        {
            Refresh();
        }

        void PCL.IRefreshable.Refresh() => IRefreshable_Refresh();
        public void Refresh()
        {
            RefreshInfo();
        }

        private bool _loaded;
        private void Init()
        {
            this.PanBack.ScrollToHome();

            RefreshInfo();

            _loaded = true;
            if (_loaded)
                return;

        }

        private void RefreshInfo()
        {
            try
            {
                string saveDatPath = System.IO.Path.Combine(PageInstanceSavesLeft.CurrentSave, "level.dat");
                using (var fs = new FileStream(saveDatPath, FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    var saveInfo = new NbtFile();
                    saveInfo.LoadFromStream(fs, NbtCompression.AutoDetect);
                    ClearInfoTable();
                    this.PanSettingsList.Children.Clear();
                    this.PanSettingsList.RowDefinitions.Clear();

                    this.Hintversion1_9.Visibility = Visibility.Collapsed;
                    this.Hintversion1_8.Visibility = Visibility.Collapsed;
                    this.Hintversion1_3.Visibility = Visibility.Collapsed;
                    this.PanSettings.Visibility = Visibility.Collapsed;

                    var gameLevel = saveInfo.RootTag.Get<NbtCompound>("Data");
                    AddInfoTable("存档名称", gameLevel.Get<NbtString>("LevelName").Value);
                    NbtString versionName = null;
                    NbtInt versionId = null;
                    var gameVersion = gameLevel.Get<NbtCompound>("Version");
                    if (gameVersion is not null)
                    {
                        gameVersion.TryGet("Name", out versionName);
                        gameVersion.TryGet("Id", out versionId);
                    }
                    bool hasDifficulty = gameLevel.Contains("Difficulty");
                    bool hasAllowCommands = gameLevel.Contains("allowCommands");

                    if (versionName is null)
                    {
                        if (hasDifficulty)
                        {
                            this.Hintversion1_9.Visibility = Visibility.Visible;
                            this.Hintversion1_9.Text = $"1.9 以下的版本无法获取存档版本";
                        }
                        else if (hasAllowCommands)
                        {
                            this.Hintversion1_8.Visibility = Visibility.Visible;
                            this.Hintversion1_8.Text = $"1.8 以下的版本无法获取存档版本和游戏难度";
                        }
                        else
                        {
                            this.Hintversion1_3.Visibility = Visibility.Visible;
                            this.Hintversion1_3.Text = $"1.3 以下的版本无法获取存档版本、游戏难度和是否允许作弊";
                        }
                    }
                    else
                    {
                        AddInfoTable("存档版本", $"{versionName.Value} ({versionId.Value})");
                    }

                    NbtLong seedNbt = null;
                    string seed;
                    if (gameLevel.TryGet("RandomSeed", out seedNbt))
                    {
                        seed = seedNbt.Value.ToString();
                    }
                    else
                    {
                        seed = gameLevel.Get<NbtCompound>("WorldGenSettings").Get<NbtLong>("seed").Value.ToString();
                    }

                    AddInfoTable("种子", seed, true, versionName?.Value, true);

                    if (hasAllowCommands)
                    {
                        this.PanSettings.Visibility = Visibility.Visible;
                        int allowCommandValue = int.Parse(gameLevel.Get<NbtByte>("allowCommands").Value.ToString());
                        var combo = new PCL.MyComboBox() { Width = 100d, HorizontalAlignment = HorizontalAlignment.Left, ToolTip = "修改设置前请确保该存档未在游戏中打开，否则会导致设置无效" };
                        combo.Items.Add(new { Value = 0, Display = "不允许" });
                        combo.Items.Add(new { Value = 1, Display = "允许" });
                        combo.SelectedValuePath = "Value";
                        combo.DisplayMemberPath = "Display";
                        combo.SelectedValue = allowCommandValue;

                        combo.SelectionChanged += (s, e) => { try { int newVal = Conversions.ToInteger(combo.SelectedValue); gameLevel.Get<NbtByte>("allowCommands").Value = (byte)newVal; using (var fileStream = new global::System.IO.FileStream(saveDatPath, global::System.IO.FileMode.Create, global::System.IO.FileAccess.Write, global::System.IO.FileShare.None)) { saveInfo.SaveToStream(fileStream, global::fNbt.NbtCompression.GZip); } global::PCL.ModMain.Hint("作弊设置修改成功", global::PCL.ModMain.HintType.Finish); } catch (global::System.Exception ex) { global::PCL.ModBase.Log(ex, "作弊设置修改失败", global::PCL.ModBase.LogLevel.Hint); } };
                        int rowIndex = this.PanSettingsList.RowDefinitions.Count;
                        this.PanSettingsList.RowDefinitions.Add(new RowDefinition() { Height = new GridLength(1d, GridUnitType.Auto) });

                        var headTextBlock = new TextBlock() { Text = "是否允许作弊", Margin = new Thickness(0d, 3d, 0d, 3d) };
                        Grid.SetRow(headTextBlock, rowIndex);
                        Grid.SetColumn(headTextBlock, 0);

                        Grid.SetRow(combo, rowIndex);
                        Grid.SetColumn(combo, 2);

                        this.PanSettingsList.Children.Add(headTextBlock);
                        this.PanSettingsList.Children.Add(combo);
                        this.PanSettingsList.RowDefinitions.Add(new RowDefinition() { Height = new GridLength(8d, GridUnitType.Pixel) });
                    }

                    if (hasDifficulty)
                    {
                        this.PanSettings.Visibility = Visibility.Visible;
                        var difficultyElement = gameLevel.Get<NbtByte>("Difficulty");
                        int difficultyValue = int.Parse(difficultyElement.Value.ToString());

                        var difficultyCombo = new PCL.MyComboBox() { Width = 100d, HorizontalAlignment = HorizontalAlignment.Left, ToolTip = "修改设置前请确保该存档未在游戏中打开，否则会导致设置无效" };
                        difficultyCombo.Items.Add(new { Value = 0, Display = "和平" });
                        difficultyCombo.Items.Add(new { Value = 1, Display = "简单" });
                        difficultyCombo.Items.Add(new { Value = 2, Display = "普通" });
                        difficultyCombo.Items.Add(new { Value = 3, Display = "困难" });
                        difficultyCombo.SelectedValuePath = "Value";
                        difficultyCombo.DisplayMemberPath = "Display";
                        difficultyCombo.SelectedValue = difficultyValue;

                        var isHardcoreCheck = gameLevel.Get<NbtByte>("hardcore");
                        bool isHardcoreMode = isHardcoreCheck.Value == Conversions.ToDouble("1");

                        var lockCheckBox = new PCL.MyCheckBox() { Text = "锁定难度", ToolTip = "锁定当前难度设置，锁定后无法在游戏中更改游戏难度", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10d, 0d, 0d, 0d) };

                        if (isHardcoreMode)
                        {
                            lockCheckBox.Visibility = Visibility.Collapsed;
                        }
                        else
                        {
                            var lockedElement = gameLevel.Get<NbtByte>("DifficultyLocked");
                            bool isLocked = lockedElement is not null && lockedElement.Value == Conversions.ToDouble("1");
                            lockCheckBox.Checked = isLocked;
                        }

                        var difficultyPanel = new StackPanel()
                        {
                            Orientation = Orientation.Horizontal,
                            HorizontalAlignment = HorizontalAlignment.Left
                        };
                        difficultyPanel.Children.Add(difficultyCombo);
                        difficultyPanel.Children.Add(lockCheckBox);





                        difficultyCombo.SelectionChanged += (s, e) => { try { if (difficultyCombo.SelectedValue is null) return; int newDifficulty = Conversions.ToInteger(difficultyCombo.SelectedValue); gameLevel.Get<NbtByte>("Difficulty").Value = (byte)newDifficulty; if (!isHardcoreMode) { int newLocked = lockCheckBox.Checked == true ? 1 : 0; if (gameLevel.Contains("DifficultyLocked")) { gameLevel.Get<NbtByte>("DifficultyLocked").Value = (byte)newLocked; } else if (newLocked == 1) { gameLevel.Add(new global::fNbt.NbtByte("DifficultyLocked", (byte)newLocked)); } } using (var fileStream = new global::System.IO.FileStream(saveDatPath, global::System.IO.FileMode.Create, global::System.IO.FileAccess.Write, global::System.IO.FileShare.None)) { saveInfo.SaveToStream(fileStream, global::fNbt.NbtCompression.GZip); } global::PCL.ModMain.Hint("难度设置修改成功", global::PCL.ModMain.HintType.Finish); } catch (global::System.Exception ex) { global::PCL.ModBase.Log(ex, "难度设置修改失败", global::PCL.ModBase.LogLevel.Hint); } };





                        lockCheckBox.Change += (sender, user) => { try { if (difficultyCombo.SelectedValue is null) return; int newDifficulty = Conversions.ToInteger(difficultyCombo.SelectedValue); gameLevel.Get<NbtByte>("Difficulty").Value = (byte)newDifficulty; if (!isHardcoreMode) { int newLocked = lockCheckBox.Checked == true ? 1 : 0; if (gameLevel.Contains("DifficultyLocked")) { gameLevel.Get<NbtByte>("DifficultyLocked").Value = (byte)newLocked; } else if (newLocked == 1) { gameLevel.Add(new global::fNbt.NbtByte("DifficultyLocked", (byte)newLocked)); } } using (var fileStream = new global::System.IO.FileStream(saveDatPath, global::System.IO.FileMode.Create, global::System.IO.FileAccess.Write, global::System.IO.FileShare.None)) { saveInfo.SaveToStream(fileStream, global::fNbt.NbtCompression.GZip); } global::PCL.ModMain.Hint("难度设置修改成功", global::PCL.ModMain.HintType.Finish); } catch (global::System.Exception ex) { global::PCL.ModBase.Log(ex, "难度设置修改失败", global::PCL.ModBase.LogLevel.Hint); } };

                        int rowIndex = this.PanSettingsList.RowDefinitions.Count;
                        this.PanSettingsList.RowDefinitions.Add(new RowDefinition() { Height = new GridLength(1d, GridUnitType.Auto) });

                        var headTextBlock = new TextBlock() { Text = "游戏难度", Margin = new Thickness(0d, 3d, 0d, 3d) };
                        Grid.SetRow(headTextBlock, rowIndex);
                        Grid.SetColumn(headTextBlock, 0);

                        Grid.SetRow(difficultyPanel, rowIndex);
                        Grid.SetColumn(difficultyPanel, 2);

                        this.PanSettingsList.Children.Add(headTextBlock);
                        this.PanSettingsList.Children.Add(difficultyPanel);
                    }

                    AddInfoTable("最后一次游玩", new DateTime(1970, 1, 1, 0, 0, 0).AddMilliseconds(long.Parse(gameLevel.Get<NbtLong>("LastPlayed").Value.ToString())).ToLocalTime().ToString());

                    NbtInt spawnX = null;
                    if (gameLevel.TryGet("SpawnX", out spawnX))
                    {
                        var spawnY = gameLevel.Get<NbtInt>("SpawnY");
                        var spawnZ = gameLevel.Get<NbtInt>("SpawnZ");
                        AddInfoTable("出生点 (X/Y/Z)", $"{spawnX.Value} / {spawnY.Value} / {spawnZ.Value}");
                    }
                    else
                    {
                        var spawnPos = gameLevel.Get<NbtCompound>("spawn").Get<NbtIntArray>("pos");
                        int spawnXPos = spawnPos[0];
                        int spawnYPos = spawnPos[1];
                        int spawnZPos = spawnPos[2];
                        AddInfoTable("出生点 (X/Y/Z)", $"{spawnXPos} / {spawnYPos} / {spawnZPos}");
                    }
                    string gameTypeName = "获取失败";

                    var isHardcore = gameLevel.Get<NbtByte>("hardcore");
                    if (isHardcore.Value == Conversions.ToDouble("1"))
                    {
                        gameTypeName = "极限模式";
                    }
                    else
                    {
                        var gameType = gameLevel.Get<NbtInt>("GameType");
                        switch (gameType.Value)
                        {
                            case 0:
                                {
                                    gameTypeName = "生存模式";
                                    break;
                                }
                            case 1:
                                {
                                    gameTypeName = "创造模式";
                                    break;
                                }
                            case 2:
                                {
                                    gameTypeName = "冒险模式";
                                    break;
                                }
                            case 3:
                                {
                                    gameTypeName = "旁观模式";
                                    break;
                                }

                            default:
                                {
                                    gameTypeName = "生存模式";
                                    break;
                                }
                        }
                    }
                    AddInfoTable("游戏模式", gameTypeName);

                    if (hasDifficulty)
                    {
                        var difficultyElement = gameLevel.Get<NbtByte>("Difficulty");
                        string difficultyName = "获取失败";
                        int difficultyValue = int.Parse(difficultyElement.Value.ToString());
                        switch (difficultyValue)
                        {
                            case 0:
                                {
                                    difficultyName = "和平";
                                    break;
                                }
                            case 1:
                                {
                                    difficultyName = "简单";
                                    break;
                                }
                            case 2:
                                {
                                    difficultyName = "普通";
                                    break;
                                }
                            case 3:
                                {
                                    difficultyName = "困难";
                                    break;
                                }
                        }
                        var lockedElement = gameLevel.Get<NbtByte>("DifficultyLocked");
                        string isDifficultyLocked = lockedElement is not null && lockedElement.Value == Conversions.ToDouble("1") || isHardcore.Value == Conversions.ToDouble("1") ? "是" : lockedElement is not null ? "否" : "获取失败";
                        if (this.Hintversion1_8.Visibility != Visibility.Visible)
                        {
                            AddInfoTable("困难度", $"{difficultyName} (是否已锁定难度：{isDifficultyLocked})");
                        }
                    }

                    long totalTicks = long.Parse(gameLevel.Get<NbtLong>("Time").Value.ToString());
                    double totalSeconds = totalTicks / 20.0d;
                    var playTime = TimeSpan.FromSeconds(totalSeconds);
                    string formattedPlayTime = $"{playTime.Days} 天 {playTime.Hours} 小时 {playTime.Minutes} 分钟";
                    AddInfoTable("游戏时长", formattedPlayTime);
                    this.PanContent.Visibility = Visibility.Visible;
                }
            }
            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, $"获取存档信息失败", PCL.ModBase.LogLevel.Msgbox);
                this.PanContent.Visibility = Visibility.Collapsed;
                this.PanSettings.Visibility = Visibility.Collapsed;
                this.Hintversion1_9.Visibility = Visibility.Collapsed;
                this.Hintversion1_8.Visibility = Visibility.Collapsed;
                this.Hintversion1_3.Visibility = Visibility.Collapsed;
            }
        }

        private void ClearInfoTable()
        {
            this.PanList.Children.Clear();
            this.PanList.RowDefinitions.Clear();
        }

        private void AddInfoTable(string head, string content, bool isSeed = false, string versionName = null, bool allowCopy = false)
        {
            var headTextBlock = new TextBlock() { Text = head, Margin = new Thickness(0d, 3d, 0d, 3d) };
            var contentStack = new StackPanel() { Orientation = Orientation.Horizontal };
            UIElement contentTextBlock;
            if (allowCopy)
            {
                var thisBtn = new PCL.MyTextButton() { Text = content, Margin = new Thickness(0d, 3d, 0d, 3d) };
                contentTextBlock = thisBtn;
                thisBtn.Click += () => { try { global::PCL.ModBase.ClipboardSet(content); } catch (global::System.Exception ex) { global::PCL.ModBase.Log(ex, "复制到剪贴板失败", global::PCL.ModBase.LogLevel.Hint); } };
            }
            else
            {
                contentTextBlock = new TextBlock() { Text = content, Margin = new Thickness(0d, 3d, 0d, 3d) };
            }
            contentStack.Children.Add(contentTextBlock);

            if (isSeed && content != "获取失败")
            {
                var BtnChunkbase = new PCL.MyIconButton()
                {
                    Logo = PCL.ModBase.Logo.IconButtonlink,
                    ToolTip = "跳转到 Chunkbase",
                    Width = 24d,
                    Height = 24d
                };
                contentStack.Children.Add(BtnChunkbase);




                BtnChunkbase.Click += () => { try { if (versionName is null) { global::PCL.ModBase.Log($"当前存档版本无法确定，因此无法跳转到 Chunkbase", global::PCL.ModBase.LogLevel.Hint); return; } if (versionName.Any(c => char.IsLetter(c))) { global::PCL.ModBase.Log($"当前存档版本 '{versionName}' 可能是预览版，不受支持，无法跳转到 Chunkbase", global::PCL.ModBase.LogLevel.Hint); return; } string[] versionParts = versionName.Split('.'); string usedVersion; if (versionName.StartsWith("1.21")) { usedVersion = versionName.Replace(".", "_"); } else if (versionName.Contains(".")) { usedVersion = string.Join("_", versionName.Split('.').Take(2)); } else { usedVersion = versionName.Replace(".", "_"); } string cbUri = $"https://www.chunkbase.com/apps/seed-map#seed={content}&platform=java_{usedVersion}&dimension=overworld"; global::PCL.ModBase.OpenWebsite(cbUri); } catch (global::System.Exception ex) { global::PCL.ModBase.Log(ex, "跳转到 Chunkbase 失败", global::PCL.ModBase.LogLevel.Hint); } };
            }

            this.PanList.Children.Add(headTextBlock);
            this.PanList.Children.Add(contentStack);
            var targetRow = new RowDefinition();
            this.PanList.RowDefinitions.Add(targetRow);
            int rowIndex = this.PanList.RowDefinitions.IndexOf(targetRow);
            Grid.SetRow(headTextBlock, rowIndex);
            Grid.SetColumn(headTextBlock, 0);
            Grid.SetRow(contentTextBlock, rowIndex);
            Grid.SetColumn(contentTextBlock, 2);
            Grid.SetRow(contentStack, rowIndex);
            Grid.SetColumn(contentStack, 2);
        }
    }
}