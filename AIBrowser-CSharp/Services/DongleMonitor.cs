using System;
using System.Threading;
using System.Threading.Tasks;
using AIBrowser.Models;

namespace AIBrowser.Services
{
    /// <summary>
    /// Background service that monitors USB dongle connection status
    /// and triggers events on disconnection
    /// </summary>
    public class DongleMonitor : IDisposable
    {
        private readonly NetworkIsolationEngine _isolationEngine;
        private Timer _monitorTimer;
        private bool _isRunning;
        private bool _lastKnownState;

        public event EventHandler DongleDisconnected;
        public event EventHandler DongleReconnected;
        public event EventHandler<DongleStatusEventArgs> StatusChanged;

        public bool IsConnected { get; private set; }
        public NetworkAdapter MonitoredAdapter { get; private set; }

        public DongleMonitor(NetworkIsolationEngine isolationEngine)
        {
            _isolationEngine = isolationEngine ?? throw new ArgumentNullException(nameof(isolationEngine));
        }

        /// <summary>
        /// Start monitoring the specified adapter
        /// </summary>
        public void StartMonitoring(NetworkAdapter adapter)
        {
            if (adapter == null)
                throw new ArgumentNullException(nameof(adapter));

            if (_isRunning)
                StopMonitoring();

            MonitoredAdapter = adapter;
            _lastKnownState = true;
            IsConnected = true;
            _isRunning = true;

            // Check every 2 seconds
            _monitorTimer = new Timer(CheckDongleStatus, null, TimeSpan.Zero, TimeSpan.FromSeconds(2));
        }

        /// <summary>
        /// Stop monitoring
        /// </summary>
        public void StopMonitoring()
        {
            _isRunning = false;
            _monitorTimer?.Dispose();
            _monitorTimer = null;
        }

        /// <summary>
        /// Check dongle status callback
        /// </summary>
        private void CheckDongleStatus(object state)
        {
            if (!_isRunning || MonitoredAdapter == null)
                return;

            try
            {
                bool currentState = _isolationEngine.IsAdapterActive(MonitoredAdapter);
                IsConnected = currentState;

                // State changed
                if (currentState != _lastKnownState)
                {
                    if (!currentState)
                    {
                        // Disconnected
                        OnDongleDisconnected();
                    }
                    else
                    {
                        // Reconnected
                        OnDongleReconnected();
                    }

                    _lastKnownState = currentState;
                }

                // Fire status event
                StatusChanged?.Invoke(this, new DongleStatusEventArgs
                {
                    IsConnected = currentState,
                    Adapter = MonitoredAdapter,
                    CheckedAt = DateTime.Now
                });
            }
            catch (Exception ex)
            {
                // Log error but don't crash
                Console.WriteLine($"DongleMonitor error: {ex.Message}");
            }
        }

        private void OnDongleDisconnected()
        {
            DongleDisconnected?.Invoke(this, EventArgs.Empty);
        }

        private void OnDongleReconnected()
        {
            DongleReconnected?.Invoke(this, EventArgs.Empty);
        }

        public void Dispose()
        {
            StopMonitoring();
        }
    }

    /// <summary>
    /// Event args for dongle status updates
    /// </summary>
    public class DongleStatusEventArgs : EventArgs
    {
        public bool IsConnected { get; set; }
        public NetworkAdapter Adapter { get; set; }
        public DateTime CheckedAt { get; set; }
    }
}
