using System;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Threading;
using System.Threading.Tasks;
using UsbOnlyAIBrowser.Models;

namespace UsbOnlyAIBrowser.Services
{
    public class NetworkMonitor : IDisposable
    {
        private readonly int _interfaceIndex;
        private Timer? _timer;
        public event EventHandler<bool>? StatusChanged; // true when ok

        public NetworkMonitor(int interfaceIndex)
        {
            _interfaceIndex = interfaceIndex;
            _timer = new Timer(OnTick, null, 0, 4000);
            NetworkChange.NetworkAddressChanged += NetworkChange_NetworkAddressChanged;
        }

        private void NetworkChange_NetworkAddressChanged(object? sender, EventArgs e)
        {
            _ = CheckAsync();
        }

        private void OnTick(object? state)
        {
            _ = CheckAsync();
        }

        private Task CheckAsync()
        {
            try
            {
                var current = AdapterService.GetAllAdapters().FirstOrDefault(a => a.InterfaceIndex == _interfaceIndex);
                bool ok = current != null && current.IPv4Address != null && current.Gateway != null;
                StatusChanged?.Invoke(this, ok);
            }
            catch
            {
                StatusChanged?.Invoke(this, false);
            }
            return Task.CompletedTask;
        }

        public void Dispose()
        {
            if (_timer != null)
            {
                _timer.Dispose();
                _timer = null;
            }
            NetworkChange.NetworkAddressChanged -= NetworkChange_NetworkAddressChanged;
        }
    }
}
