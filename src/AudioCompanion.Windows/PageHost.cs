using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Controls;

namespace AudioCompanion.Windows;

// A headerless page router must expose its selected page to accessibility tools;
// the standard TabControl peer expects a visible tab-header items host.
public sealed class PageHost : TabControl
{
    protected override AutomationPeer OnCreateAutomationPeer()=>new PageHostPeer(this);
    private sealed class PageHostPeer(PageHost owner) : FrameworkElementAutomationPeer(owner)
    {
        protected override AutomationControlType GetAutomationControlTypeCore()=>AutomationControlType.Pane;
        protected override string GetClassNameCore()=>nameof(PageHost);
        protected override List<AutomationPeer>? GetChildrenCore()=>owner.SelectedContent is UIElement content&&UIElementAutomationPeer.CreatePeerForElement(content) is {} peer ? [peer] : base.GetChildrenCore();
    }
}
