using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using Microsoft.VisualBasic;
using Newtonsoft.Json.Linq;

namespace PCL
{

    public partial class PageOtherFeedback
    {

        public class Feedback
        {
            public string User { get; set; }
            public string Title { get; set; }
            public DateTime Time { get; set; }
            public string Content { get; set; }
            public string Url { get; set; }
            public string ID { get; set; }
            public List<string> Tags { get; set; } = new List<string>();
            public bool Open { get; set; } = true;
            public string Type { get; set; }
        }

        public enum TagID : long
        {
            Processing = 6820804544L,
            WaitingProcess = 6820804546L,
            Completed = 6820804547L,
            Decline = 6820804539L,
            Ignored = 8064650117L,
            Duplicate = 6820804541L,
            Wait = 8743070786L,
            Pause = 8558220235L,
            Upnext = 8550609020L
        }

        private new bool IsLoaded = false;

        public PageOtherFeedback()
        {
            Loader = new PCL.ModLoader.LoaderTask<int, List<Feedback>>("FeedbackList", this.FeedbackListGet);
            this.Loaded += PageOtherFeedback_Loaded;
        }
        private void PageOtherFeedback_Loaded(object sender, RoutedEventArgs e)
        {
            this.PageLoaderInit(this.Load, this.PanLoad, this.PanContent, this.PanInfo, Loader, (_) => RefreshList());
            // 重复加载部分
            this.PanBack.ScrollToHome();
            // 非重复加载部分
            if (IsLoaded)
                return;
            IsLoaded = true;

        }

        public PCL.ModLoader.LoaderTask<int, List<Feedback>> Loader;

        public void FeedbackListGet(PCL.ModLoader.LoaderTask<int, List<Feedback>> Task)
        {
            JArray list;
            list = (JArray)PCL.ModNet.NetGetCodeByRequestRetry("https://api.github.com/repos/PCL-Community/PCL2-CE/issues?state=all&sort=created&per_page=200", IsJson: true, UseBrowserUserAgent: true); // 获取近期 200 条数据就够了
            if (list is null)
                throw new Exception("无法获取到内容");
            var res = new List<Feedback>();
            foreach (JObject i in list)
            {
                var item = new Feedback()
                {
                    Title = i["title"].ToString(),
                    Url = i["html_url"].ToString(),
                    Content = i["body"].ToString(),
                    Time = DateTime.Parse(i["created_at"].ToString()),
                    User = i["user"]["login"].ToString(),
                    ID = (string)i["number"],
                    Open = i["state"].ToString().Equals("open")
                };
                string issueType = "未分类";
                var typeToken = i["type"];
                if (typeToken is not null && typeToken.Type == JTokenType.Object)
                {
                    var typeNameToken = typeToken["name"];
                    if (typeNameToken is not null)
                    {
                        issueType = typeNameToken.ToString().ToLower();
                    }
                }
                item.Type = issueType;
                JArray thisTags = (JArray)i["labels"];
                foreach (JObject thisTag in thisTags)
                    item.Tags.Add((string)thisTag["id"]);
                res.Add(item);
            }
            Task.Output = res;
        }
        private string AppendTypeToStatus(string status, string typeName)
        {
            if (string.IsNullOrEmpty(typeName))
                return status;

            // 统一转为小写比较
            string lowerType = typeName.ToLower();

            // 允许追加的类型列表
            var allowedTypes = new List<string>() { "bug", "崩溃", "新功能", "优化", "未分类", "任务" };

            // 如果类型在允许列表中，则追加
            if (allowedTypes.Contains(lowerType))
            {
                return status + "-" + typeName;
            }

            return status;
        }
        public void RefreshList()
        {
            this.PanListProcessing.Children.Clear();
            this.PanListWaitingProcess.Children.Clear();
            this.PanListWait.Children.Clear();
            this.PanListPause.Children.Clear();
            this.PanListUpnext.Children.Clear();
            this.PanListCompleted.Children.Clear();
            this.PanListDecline.Children.Clear();
            this.PanListIgnored.Children.Clear();
            foreach (var item in Loader.Output)
            {
                string StatusDesc = "???";
                string commonInfo = $"{item.User} | {item.Time} | 类型: {item.Type}";

                Action clickHandler = () => { switch (PCL.ModMain.MyMsgBoxMarkdown($"提交者：{item.User}（{TimeUtils.GetTimeSpanString(item.Time - DateTime.Now, false)}）" + Constants.vbCrLf + $"状态：{item.Tags} | 类型：{item.Type}" + Constants.vbCrLf + Constants.vbCrLf + $"{item.Content}", $"#{item.ID} {item.Title}", Button2: "查看详情")) { case 2: { PCL.ModBase.OpenWebsite(item.Url); break; } } }; // 打开 GitHub Issue 链接

                // 正在处理

                if (item.Tags.Contains(((long)TagID.Processing).ToString()))
                {
                    var li = new PCL.MyListItem();
                    li.Title = item.Title;
                    li.Type = PCL.MyListItem.CheckType.Clickable;
                    li.Info = commonInfo;
                    li.Logo = PCL.ModBase.PathImage + "Blocks/CommandBlock.png";
                    li.Tags = item.Type;

                    li.Click += (object sender, global::System.Windows.RoutedEventArgs e) => { switch (global::PCL.ModMain.MyMsgBoxMarkdown($"提交者：{item.User}（{TimeUtils.GetTimeSpanString(item.Time - (global::System.DateTime.Now), false)}）" + global::Microsoft.VisualBasic.Constants.vbCrLf + $"类型：{item.Type}" + global::Microsoft.VisualBasic.Constants.vbCrLf + global::Microsoft.VisualBasic.Constants.vbCrLf + $"{item.Content}", $"#{item.ID} {item.Title}", Button2: "查看详情")) { case 2: { global::PCL.ModBase.OpenWebsite(item.Url); break; } } };

                    this.PanListProcessing.Children.Add(li);
                }

                // 等待处理

                if (item.Tags.Contains(((long)TagID.WaitingProcess).ToString()))
                {
                    var li = new PCL.MyListItem();
                    li.Title = item.Title;
                    li.Type = PCL.MyListItem.CheckType.Clickable;
                    li.Info = commonInfo;
                    li.Logo = PCL.ModBase.PathImage + "Blocks/RedstoneBlock.png";
                    li.Tags = item.Type;

                    li.Click += (object sender, global::System.Windows.RoutedEventArgs e) => { switch (global::PCL.ModMain.MyMsgBoxMarkdown($"提交者：{item.User}（{TimeUtils.GetTimeSpanString(item.Time - (global::System.DateTime.Now), false)}）" + global::Microsoft.VisualBasic.Constants.vbCrLf + $"类型：{item.Type}" + global::Microsoft.VisualBasic.Constants.vbCrLf + global::Microsoft.VisualBasic.Constants.vbCrLf + $"{item.Content}", $"#{item.ID} {item.Title}", Button2: "查看详情")) { case 2: { global::PCL.ModBase.OpenWebsite(item.Url); break; } } };

                    this.PanListWaitingProcess.Children.Add(li);
                }

                // WAIT

                if (item.Tags.Contains(((long)TagID.Wait).ToString()))
                {
                    var li = new PCL.MyListItem();
                    li.Title = item.Title;
                    li.Type = PCL.MyListItem.CheckType.Clickable;
                    li.Info = commonInfo;
                    li.Logo = PCL.ModBase.PathImage + "Blocks/Anvil.png";
                    li.Tags = item.Type;

                    li.Click += (object sender, global::System.Windows.RoutedEventArgs e) => { switch (global::PCL.ModMain.MyMsgBoxMarkdown($"提交者：{item.User}（{TimeUtils.GetTimeSpanString(item.Time - (global::System.DateTime.Now), false)}）" + global::Microsoft.VisualBasic.Constants.vbCrLf + $"类型：{item.Type}" + global::Microsoft.VisualBasic.Constants.vbCrLf + global::Microsoft.VisualBasic.Constants.vbCrLf + $"{item.Content}", $"#{item.ID} {item.Title}", Button2: "查看详情")) { case 2: { global::PCL.ModBase.OpenWebsite(item.Url); break; } } };

                    this.PanListWait.Children.Add(li);
                }

                // PAUSE

                if (item.Tags.Contains(((long)TagID.Pause).ToString()))
                {
                    var li = new PCL.MyListItem();
                    li.Title = item.Title;
                    li.Type = PCL.MyListItem.CheckType.Clickable;
                    li.Info = commonInfo;
                    li.Logo = PCL.ModBase.PathImage + "Blocks/RedstoneLampOff.png";
                    li.Tags = item.Type;

                    li.Click += (object sender, global::System.Windows.RoutedEventArgs e) => { switch (global::PCL.ModMain.MyMsgBoxMarkdown($"提交者：{item.User}（{TimeUtils.GetTimeSpanString(item.Time - (global::System.DateTime.Now), false)}）" + global::Microsoft.VisualBasic.Constants.vbCrLf + $"类型：{item.Type}" + global::Microsoft.VisualBasic.Constants.vbCrLf + global::Microsoft.VisualBasic.Constants.vbCrLf + $"{item.Content}", $"#{item.ID} {item.Title}", Button2: "查看详情")) { case 2: { global::PCL.ModBase.OpenWebsite(item.Url); break; } } };

                    this.PanListPause.Children.Add(li);
                }

                // UP NEXT

                if (item.Tags.Contains(((long)TagID.Upnext).ToString()))
                {
                    var li = new PCL.MyListItem();
                    li.Title = item.Title;
                    li.Type = PCL.MyListItem.CheckType.Clickable;
                    li.Info = commonInfo;
                    li.Logo = PCL.ModBase.PathImage + "Blocks/RedstoneLampOn.png";
                    li.Tags = item.Type;

                    li.Click += (object sender, global::System.Windows.RoutedEventArgs e) => { switch (global::PCL.ModMain.MyMsgBoxMarkdown($"提交者：{item.User}（{TimeUtils.GetTimeSpanString(item.Time - (global::System.DateTime.Now), false)}）" + global::Microsoft.VisualBasic.Constants.vbCrLf + $"类型：{item.Type}" + global::Microsoft.VisualBasic.Constants.vbCrLf + global::Microsoft.VisualBasic.Constants.vbCrLf + $"{item.Content}", $"#{item.ID} {item.Title}", Button2: "查看详情")) { case 2: { global::PCL.ModBase.OpenWebsite(item.Url); break; } } };

                    this.PanListUpnext.Children.Add(li);
                }

                // 已完成

                if (item.Tags.Contains(((long)TagID.Completed).ToString()))
                {
                    var li = new PCL.MyListItem();
                    li.Title = item.Title;
                    li.Type = PCL.MyListItem.CheckType.Clickable;
                    li.Info = commonInfo;
                    li.Logo = PCL.ModBase.PathImage + "Blocks/Grass.png";
                    li.Tags = item.Type;

                    li.Click += (object sender, global::System.Windows.RoutedEventArgs e) => { switch (global::PCL.ModMain.MyMsgBoxMarkdown($"提交者：{item.User}（{TimeUtils.GetTimeSpanString(item.Time - (global::System.DateTime.Now), false)}）" + global::Microsoft.VisualBasic.Constants.vbCrLf + $"类型：{item.Type}" + global::Microsoft.VisualBasic.Constants.vbCrLf + global::Microsoft.VisualBasic.Constants.vbCrLf + $"{item.Content}", $"#{item.ID} {item.Title}", Button2: "查看详情")) { case 2: { global::PCL.ModBase.OpenWebsite(item.Url); break; } } };

                    this.PanListCompleted.Children.Add(li);
                }

                // 已拒绝

                if (item.Tags.Contains(((long)TagID.Decline).ToString()))
                {
                    var li = new PCL.MyListItem();
                    li.Title = item.Title;
                    li.Type = PCL.MyListItem.CheckType.Clickable;
                    li.Info = commonInfo;
                    li.Logo = PCL.ModBase.PathImage + "Blocks/CobbleStone.png";
                    li.Tags = item.Type;

                    li.Click += (object sender, global::System.Windows.RoutedEventArgs e) => { switch (global::PCL.ModMain.MyMsgBoxMarkdown($"提交者：{item.User}（{TimeUtils.GetTimeSpanString(item.Time - (global::System.DateTime.Now), false)}）" + global::Microsoft.VisualBasic.Constants.vbCrLf + $"类型：{item.Type}" + global::Microsoft.VisualBasic.Constants.vbCrLf + global::Microsoft.VisualBasic.Constants.vbCrLf + $"{item.Content}", $"#{item.ID} {item.Title}", Button2: "查看详情")) { case 2: { global::PCL.ModBase.OpenWebsite(item.Url); break; } } };

                    this.PanListDecline.Children.Add(li);
                }

                // 已忽略

                if (item.Tags.Contains(((long)TagID.Ignored).ToString()))
                {
                    var li = new PCL.MyListItem();
                    li.Title = item.Title;
                    li.Type = PCL.MyListItem.CheckType.Clickable;
                    li.Info = commonInfo;
                    li.Logo = PCL.ModBase.PathImage + "Blocks/CobbleStone.png";
                    li.Tags = item.Type;

                    li.Click += (object sender, global::System.Windows.RoutedEventArgs e) => { switch (global::PCL.ModMain.MyMsgBoxMarkdown($"提交者：{item.User}（{TimeUtils.GetTimeSpanString(item.Time - (global::System.DateTime.Now), false)}）" + global::Microsoft.VisualBasic.Constants.vbCrLf + $"类型：{item.Type}" + global::Microsoft.VisualBasic.Constants.vbCrLf + global::Microsoft.VisualBasic.Constants.vbCrLf + $"{item.Content}", $"#{item.ID} {item.Title}", Button2: "查看详情")) { case 2: { global::PCL.ModBase.OpenWebsite(item.Url); break; } } };

                    this.PanListIgnored.Children.Add(li);
                }
                this.PanContentDecline.Visibility = this.PanListDecline.Children.Count.Equals(0) ? Visibility.Collapsed : Visibility.Visible;
                this.PanContentCompleted.Visibility = this.PanListCompleted.Children.Count.Equals(0) ? Visibility.Collapsed : Visibility.Visible;
                this.PanContentWaitingProcess.Visibility = this.PanListWaitingProcess.Children.Count.Equals(0) ? Visibility.Collapsed : Visibility.Visible;
                this.PanContentProcessing.Visibility = this.PanListProcessing.Children.Count.Equals(0) ? Visibility.Collapsed : Visibility.Visible;
                this.PanContentIgnored.Visibility = this.PanListIgnored.Children.Count.Equals(0) ? Visibility.Collapsed : Visibility.Visible;
                this.PanContentWait.Visibility = this.PanListWait.Children.Count.Equals(0) ? Visibility.Collapsed : Visibility.Visible;
                this.PanContentPause.Visibility = this.PanListPause.Children.Count.Equals(0) ? Visibility.Collapsed : Visibility.Visible;
                this.PanContentUpnext.Visibility = this.PanListUpnext.Children.Count.Equals(0) ? Visibility.Collapsed : Visibility.Visible;
            }
        }

        private void Feedback_Click(object sender, MouseButtonEventArgs e)
        {
            PageOtherLeft.TryFeedback();
        }
    }
}