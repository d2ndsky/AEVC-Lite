using System;
using SharpHook;
using SharpHook.Native;

namespace AEVC.Core.Services
{
    public class GlobalHotkeyService : IDisposable
    {
        private SimpleGlobalHook _hook;
        private bool _isRunning;

        public event EventHandler<string>? OnKeyPressed;
        public event EventHandler<string>? OnKeyReleased;

        public GlobalHotkeyService()
        {
            _hook = new SimpleGlobalHook();
            _hook.KeyPressed += HandleKeyPressed;
            _hook.KeyReleased += HandleKeyReleased;
        }

        private void HandleKeyPressed(object? sender, KeyboardHookEventArgs e)
        {
            OnKeyPressed?.Invoke(this, e.Data.KeyCode.ToString());
        }

        private void HandleKeyReleased(object? sender, KeyboardHookEventArgs e)
        {
            OnKeyReleased?.Invoke(this, e.Data.KeyCode.ToString());
        }

        public void Start()
        {
            if (_isRunning) return;
            _isRunning = true;
            _hook.RunAsync();
        }

        public void Stop()
        {
            _isRunning = false;
            _hook.Dispose();
        }

        public void Dispose()
        {
            Stop();
        }
    }
}
