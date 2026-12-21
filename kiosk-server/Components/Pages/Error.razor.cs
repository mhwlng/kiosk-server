
using System.Diagnostics;
using Microsoft.AspNetCore.Components;
using kiosk_server.Services;
using kiosk_server.Components.Layout;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text.Json;

namespace kiosk_server.Components.Pages
{
    public partial class Error
    {
        [CascadingParameter]
        private HttpContext? HttpContext { get; set; }

        private string? RequestId { get; set; }

        private bool ShowRequestId => !string.IsNullOrEmpty(RequestId);

        protected override void OnInitialized() => RequestId = Activity.Current?.Id ?? HttpContext?.TraceIdentifier;
    }
}

