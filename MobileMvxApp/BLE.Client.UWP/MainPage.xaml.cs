

// The Blank Page item template is documented at https://go.microsoft.com/fwlink/?LinkId=402352&clcid=0x409

using System;
using System.Runtime.InteropServices;
using Windows.Foundation;
using Windows.Graphics.Display;
using Windows.UI.ViewManagement;

namespace BLE.Client.UWP
{
    /// <summary>
    /// An empty page that can be used on its own or navigated to within a Frame.
    /// </summary>
    public sealed partial class MainPage
    {
        const int SM_CXSCREEN = 0;
        const int SM_CYSCREEN = 1;

        [DllImport("user32.dll")]
        static extern int GetSystemMetrics(int nIndex);

        public MainPage()
        {
            this.InitializeComponent();
            this.Loaded += (s, e) => ResizeWindowToDisplay();
        }

        /// <summary>
        /// Resize the window to the size of the screen it is shown on.
        /// On UWP, Device.Info.ScaledScreenSize is Window.Current.Bounds, so the
        /// ListView of the Inventory page reports the wanted height as
        /// Max(window width, window height). When the window is too short, the
        /// Xamarin.Forms StackLayout compression squeezes the ListView down to
        /// its Minimum (40), the tag list disappears and the buttons below it
        /// move up. A bigger window moves that trigger out of the way.
        /// </summary>
        void ResizeWindowToDisplay()
        {
            try
            {
                var scale = DisplayInformation.GetForCurrentView().RawPixelsPerViewPixel;
                if (scale <= 0)
                    scale = 1;

                // screen size in device independent pixels, with a margin so that
                // the window does not cover the task bar
                var width = GetSystemMetrics(SM_CXSCREEN) / scale - 16;
                var height = GetSystemMetrics(SM_CYSCREEN) / scale - 64;

                if (width > 0 && height > 0)
                    ApplicationView.GetForCurrentView().TryResizeView(new Size(width, height));
            }
            catch (Exception)
            {
                // resizing is a convenience only, a failure must not break the app
            }
        }
    }
}
