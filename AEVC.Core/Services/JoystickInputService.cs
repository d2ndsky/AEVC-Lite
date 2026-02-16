using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using SharpDX.DirectInput;
using SharpDX.XInput;

namespace AEVC.Core.Services
{
    public class JoystickInputService : IDisposable
    {
        private DirectInput _directInput;
        private List<SharpDX.DirectInput.Joystick> _joysticks = new();
        private List<Controller> _gamepads = new();
        private bool _isRunning;
        private Guid? _specificJoystick;

        public event EventHandler<int>? OnButtonPressed;
        public event EventHandler<int>? OnButtonReleased;

        public string LastTriggeredDeviceName { get; private set; } = "Unknown";
        public Guid LastTriggeredDeviceGuid { get; private set; }

        public JoystickInputService()
        {
            _directInput = new DirectInput();
        }

        public List<DeviceInstance> GetAvailableJoysticks()
        {
            return _directInput.GetDevices(DeviceClass.GameControl, DeviceEnumerationFlags.AttachedOnly).ToList();
        }

        public void Initialize(Guid? specificJoystick)
        {
            Stop();
            _joysticks.Clear();
            _gamepads.Clear();
            _specificJoystick = specificJoystick;

            // Initialize DirectInput (Joysticks/HOTAS)
            var devices = GetAvailableJoysticks();
            foreach (var device in devices)
            {
                if (specificJoystick.HasValue && device.InstanceGuid != specificJoystick.Value)
                    continue;

                var joystick = new SharpDX.DirectInput.Joystick(_directInput, device.InstanceGuid);
                joystick.Acquire();
                _joysticks.Add(joystick);
            }

            // Initialize XInput (Gamepads)
            for (int i = 0; i < 4; i++)
            {
                var controller = new Controller((UserIndex)i);
                if (controller.IsConnected)
                {
                    _gamepads.Add(controller);
                }
            }
        }

        private Task? _pollingTask;
        private CancellationTokenSource? _cts;

        public void Start()
        {
            if (_pollingTask != null && !_pollingTask.IsCompleted) return;
            
            _isRunning = true;
            _cts = new CancellationTokenSource();
            var token = _cts.Token;

            _pollingTask = Task.Run(() =>
            {
                var lastStates = new Dictionary<Guid, bool[]>();
                var lastGamepadStates = new Dictionary<UserIndex, ushort>();

                while (_isRunning && !token.IsCancellationRequested)
                {
                    // Poll DirectInput Joysticks
                    foreach (var joystick in _joysticks)
                    {
                        try
                        {
                            joystick.Poll();
                            var state = joystick.GetCurrentState();
                            var buttons = state.Buttons;
                            var guid = joystick.Information.InstanceGuid;

                            if (!lastStates.ContainsKey(guid))
                            {
                                // First time seeing this device in this session. 
                                // Store current state but DO NOT fire events to avoid "stuck button" immediate triggers.
                                lastStates[guid] = buttons.ToArray(); // Clone
                                continue;
                            }

                            var prev = lastStates[guid];

                            for (int i = 0; i < buttons.Length; i++)
                            {
                                if (buttons[i] && !prev[i])
                                {
                                    LastTriggeredDeviceName = joystick.Information.ProductName;
                                    LastTriggeredDeviceGuid = guid;
                                    OnButtonPressed?.Invoke(this, i);
                                }
                                if (!buttons[i] && prev[i])
                                {
                                    LastTriggeredDeviceName = joystick.Information.ProductName;
                                    LastTriggeredDeviceGuid = guid;
                                    OnButtonReleased?.Invoke(this, i);
                                }
                                
                                prev[i] = buttons[i];
                            }
                        }
                        catch { }
                    }

                    // Poll XInput Gamepads
                    foreach (var gamepad in _gamepads)
                    {
                        try
                        {
                            var state = gamepad.GetState();
                            var buttons = (ushort)state.Gamepad.Buttons;

                            if (!lastGamepadStates.ContainsKey(gamepad.UserIndex))
                                lastGamepadStates[gamepad.UserIndex] = 0;

                            var prev = lastGamepadStates[gamepad.UserIndex];

                            if (buttons != prev)
                            {
                                foreach (GamepadButtonFlags flag in Enum.GetValues(typeof(GamepadButtonFlags)))
                                {
                                    if (flag == GamepadButtonFlags.None) continue;
                                    
                                    bool isPressed = (state.Gamepad.Buttons & flag) == flag;
                                    bool wasPressed = ((GamepadButtonFlags)prev & flag) == flag;

                                    if (isPressed && !wasPressed)
                                        OnButtonPressed?.Invoke(this, (int)flag + 1000); 
                                    if (!isPressed && wasPressed)
                                        OnButtonReleased?.Invoke(this, (int)flag + 1000);
                                }
                                lastGamepadStates[gamepad.UserIndex] = buttons;
                            }
                        }
                        catch { }
                    }

                    System.Threading.Thread.Sleep(10);
                }
            }, token);
        }

        public void Stop()
        {
            _isRunning = false;
            _cts?.Cancel();
            try { _pollingTask?.Wait(50); } catch { } 
        }
        public void Dispose()
        {
            Stop();
            foreach (var j in _joysticks) j.Dispose();
            _directInput.Dispose();
        }
    }
}
