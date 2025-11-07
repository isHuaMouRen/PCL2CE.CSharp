
namespace PCL
{
    public interface IMyRadio
    {
        event CheckEventHandler Check;

        delegate void CheckEventHandler(object sender, PCL.ModBase.RouteEventArgs e);
        event ChangedEventHandler Changed;

        delegate void ChangedEventHandler(object sender, PCL.ModBase.RouteEventArgs e);
    }
}