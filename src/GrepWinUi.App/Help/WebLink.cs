using System.ComponentModel;
using System.Diagnostics;

namespace GrepWinUi.App.Help;

/// <summary>Opens web addresses in the user's normal browser.</summary>
internal static class WebLink
{
    /// <summary>True for a web address (http, https), false for a page of the program.</summary>
    public static bool IsWeb(string address) =>
        Uri.TryCreate(address, UriKind.Absolute, out Uri? uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);

    /// <summary>Opens <paramref name="address"/>; anything but a web address is ignored.</summary>
    public static void Open(IWin32Window owner, string address)
    {
        if (!IsWeb(address))
        {
            return;
        }
        try
        {
            Process.Start(new ProcessStartInfo(address) { UseShellExecute = true })?.Dispose();
        }
        catch (Win32Exception ex)
        {
            MessageBox.Show(owner, $"{address}\n\n{ex.Message}", "Page not opened", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
