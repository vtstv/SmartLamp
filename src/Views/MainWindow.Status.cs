// ============================================================================
// Copyright (c) 2026 Murr (https://github.com/vtstv). All rights reserved.
// Licensed under the MIT License. See LICENSE file in the project root.
// ============================================================================

using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using SmartLampApp.Services;

using ColorConverter = System.Windows.Media.ColorConverter;
using Color = System.Windows.Media.Color;

namespace SmartLampApp
{
    public partial class MainWindow : Window
    {
        private int _consecutiveOfflineCount = 0;

        private static readonly SolidColorBrush BrushOnline = CreateFrozenBrush("#10B981");
        private static readonly SolidColorBrush BrushConnecting = CreateFrozenBrush("#0284C7");
        private static readonly SolidColorBrush BrushOffline = CreateFrozenBrush("#FF1744");
        private static readonly SolidColorBrush BrushWarning = CreateFrozenBrush("#FF9100");

        private static SolidColorBrush CreateFrozenBrush(string hex)
        {
            var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
            brush.Freeze();
            return brush;
        }

        private void UpdateStatusPill(string text, SolidColorBrush brush)
        {
            if (TxtStatus != null && (TxtStatus.Text != text || !ReferenceEquals(PillStatus.Background, brush)))
            {
                PillStatus.Background = brush;
                TxtStatus.Text = text;
            }
            if (TxtCompactStatus != null && (TxtCompactStatus.Text != text || (PillCompactStatus != null && !ReferenceEquals(PillCompactStatus.Background, brush))))
            {
                if (PillCompactStatus != null) PillCompactStatus.Background = brush;
                TxtCompactStatus.Text = text;
            }
        }

        private async Task RefreshStatusAsync(bool showConnecting = false)
        {
            if (_isRefreshingStatus) return;
            _isRefreshingStatus = true;
            try
            {
                if (_config.is_group_control_active)
                {
                    var grp = _protocol.GetActiveGroup();
                    if (grp != null)
                    {
                        UpdateStatusPill("👥 GROUP ACTIVE", BrushOnline);
                        if (TxtCompactDevice != null) TxtCompactDevice.Text = $"{grp.Icon} {grp.Name}";
                        _isPowerOn = grp.MasterPowerOn;
                        UpdatePowerButtonUi();
                        return;
                    }
                }

                if (!_protocol.IsConfigured)
                {
                    UpdateStatusPill("⚠️ KEY REQUIRED", BrushWarning);
                    _isPowerOn = false;
                    UpdatePowerButtonUi();
                    return;
                }

                if (showConnecting)
                {
                    UpdateStatusPill("⏳ CONNECTING...", BrushConnecting);
                }

                LampStatus status;
                try
                {
                    status = await Task.Run(() => _protocol.GetStatusAsync());
                }
                catch
                {
                    status = new LampStatus { IsOnline = false, ErrorMessage = "Status query failed" };
                }

                if (!status.IsOnline)
                {
                    if (showConnecting)
                    {
                        _consecutiveOfflineCount = 2;
                    }
                    else
                    {
                        _consecutiveOfflineCount++;
                    }

                    if (_consecutiveOfflineCount >= 2)
                    {
                        UpdateStatusPill("❌ OFFLINE", BrushOffline);
                        _isPowerOn = false;
                        UpdatePowerButtonUi();
                    }
                    return;
                }

                _consecutiveOfflineCount = 0;
                UpdateStatusPill("🟢 ONLINE", BrushOnline);

                var currentActive = _protocol.GetActiveDevice();
                if (TxtCompactDevice != null && currentActive != null)
                {
                    TxtCompactDevice.Text = currentActive.Name;
                }

                ApplyStatusToUi(status);
            }
            finally
            {
                _isRefreshingStatus = false;
            }
        }

        private void OnIncomingPushStatus(LampStatus status)
        {
            Dispatcher.InvokeAsync(() =>
            {
                if (status == null || !status.IsOnline) return;
                _consecutiveOfflineCount = 0;
                UpdateStatusPill("🟢 ONLINE", BrushOnline);
                ApplyStatusToUi(status);
            });
        }

        private void ApplyStatusToUi(LampStatus status)
        {
            bool isUserActive = (DateTime.UtcNow - _lastUserCommandTime).TotalSeconds < 4.0;
            if (!isUserActive)
            {
                var active = _protocol.GetActiveDevice();
                if (status.HasPowerState)
                {
                    _isPowerOn = status.IsPowerOn;
                    if (active != null) active.last_power_on = status.IsPowerOn;
                }
                if (status.HasMode && !string.IsNullOrWhiteSpace(status.Mode))
                {
                    _currentMode = status.Mode;
                }

                if (status.Brightness > 0)
                {
                    _isUpdatingUi = true;
                    try
                    {
                        SliderBright.Value = status.Brightness;
                        TxtBrightVal.Text = $"{status.Brightness}%";
                        if (SliderCompactBright != null) SliderCompactBright.Value = status.Brightness;
                        if (TxtCompactBrightVal != null) TxtCompactBrightVal.Text = $"{status.Brightness}%";
                        if (active != null) active.last_brightness = status.Brightness;
                        _config.last_brightness = status.Brightness;
                    }
                    finally { _isUpdatingUi = false; }
                }
                if (status.ColorTempK >= 2700)
                {
                    _isUpdatingUi = true;
                    try
                    {
                        SliderTemp.Value = status.ColorTempK;
                        TxtTempVal.Text = $"{status.ColorTempK}K";
                        if (SliderCompactTemp != null) SliderCompactTemp.Value = status.ColorTempK;
                        if (TxtCompactTempVal != null) TxtCompactTempVal.Text = $"{status.ColorTempK}K";
                        if (active != null) active.last_temp = status.ColorTempK;
                        _config.last_temp = status.ColorTempK;
                    }
                    finally { _isUpdatingUi = false; }
                }
                if (!string.IsNullOrWhiteSpace(status.ColorHex) && status.Mode == "colour")
                {
                    TxtHexCode.Text = status.ColorHex;
                }
            }
            UpdatePowerButtonUi();
        }
    }
}
