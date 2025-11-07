using System;
using System.Windows;
using Microsoft.VisualBasic.CompilerServices;

namespace PCL
{
    public partial class PageInstanceModDisabled
    {

        private void BtnDownload_Click(object sender, EventArgs e)
        {
            PCL.ModMain.FrmMain.PageChange((PCL.FormMain.PageStackData)PCL.FormMain.PageType.Download, PCL.FormMain.PageSubType.DownloadInstall);
        }
        private void BtnVersion_Click(object sender, EventArgs e)
        {
            PCL.ModMain.FrmMain.PageChange((PCL.FormMain.PageStackData)PCL.FormMain.PageType.Launch); // 在实例选择页面选定实例的时候只会返回一层，因此如果不先锚定 Launch，在选择实例后会回退到实例设置的这个页面
            PCL.ModMain.FrmMain.PageChange((PCL.FormMain.PageStackData)PCL.FormMain.PageType.InstanceSelect);
        }

        public void BtnDownload_Loaded()
        {
            var NewVisibility = Conversions.ToBoolean(PCL.ModBase.Setup.Get("UiHiddenPageDownload") && !PageSetupUI.HiddenForceShow || (PCL.ModMain.FrmSelectRight is null ? false : PCL.ModMain.FrmSelectRight.ShowHidden)) ? Visibility.Collapsed : Visibility.Visible;
            if (this.BtnDownload.Visibility != NewVisibility)
            {
                this.BtnDownload.Visibility = NewVisibility;
                this.PanMain.TriggerForceResize();
            }
        }

    }
}