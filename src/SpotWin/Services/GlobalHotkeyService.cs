using System.Diagnostics;
using System.Runtime.InteropServices;
using SpotWin.Interop;

namespace SpotWin.Services;

public sealed class GlobalHotkeyService : IDisposable
{
    private const int ChordDebounceMs = 70;

    private readonly object _gate = new();
    private NativeMethods.LowLevelKeyboardProc? _hookProc;
    private IntPtr _hookHandle;
    private Timer? _triggerTimer;
    private bool _winDown;
    private bool _altDown;
    private bool _chordCandidate;
    private bool _nonModifierDuringChord;
    private bool _triggeredChord;
    private bool _suppressModifierRelease;
    private int _timerVersion;
    private bool _disposed;

    public event EventHandler? HotkeyPressed;

    public void Start()
    {
        if (_hookHandle != IntPtr.Zero)
        {
            return;
        }

        _hookProc = HookCallback;
        var moduleHandle = NativeMethods.GetModuleHandle(null);
        _hookHandle = NativeMethods.SetWindowsHookEx(
            NativeMethods.WH_KEYBOARD_LL,
            _hookProc,
            moduleHandle,
            0);

        if (_hookHandle == IntPtr.Zero)
        {
            var error = Marshal.GetLastWin32Error();
            throw new InvalidOperationException($"Failed to install keyboard hook. Win32 error: {error}");
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _triggerTimer?.Dispose();

        if (_hookHandle != IntPtr.Zero)
        {
            NativeMethods.UnhookWindowsHookEx(_hookHandle);
            _hookHandle = IntPtr.Zero;
        }

        GC.SuppressFinalize(this);
    }

    private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode < 0)
        {
            return NativeMethods.CallNextHookEx(_hookHandle, nCode, wParam, lParam);
        }

        var message = wParam.ToInt32();
        var keyboard = Marshal.PtrToStructure<NativeMethods.KbdLlHookStruct>(lParam);
        var vkCode = keyboard.VkCode;

        var isKeyDown = message is NativeMethods.WM_KEYDOWN or NativeMethods.WM_SYSKEYDOWN;
        var isKeyUp = message is NativeMethods.WM_KEYUP or NativeMethods.WM_SYSKEYUP;

        if (!isKeyDown && !isKeyUp)
        {
            return NativeMethods.CallNextHookEx(_hookHandle, nCode, wParam, lParam);
        }

        var isModifier = IsWinKey(vkCode) || IsAltKey(vkCode);
        var suppress = false;
        var fireHotkey = false;

        lock (_gate)
        {
            if (isKeyDown)
            {
                if (IsWinKey(vkCode))
                {
                    _winDown = true;
                }
                else if (IsAltKey(vkCode))
                {
                    _altDown = true;
                }
                else if (_chordCandidate && !_triggeredChord)
                {
                    _nonModifierDuringChord = true;
                    CancelPendingChord();
                }

                if (isModifier && _winDown && _altDown && !_triggeredChord)
                {
                    StartPendingChord();
                }
            }
            else
            {
                suppress = isModifier && _suppressModifierRelease;

                if (isModifier &&
                    _chordCandidate &&
                    !_triggeredChord &&
                    !_nonModifierDuringChord &&
                    _winDown &&
                    _altDown)
                {
                    MarkChordTriggered();
                    suppress = true;
                    fireHotkey = true;
                }

                if (IsWinKey(vkCode))
                {
                    _winDown = false;
                }
                else if (IsAltKey(vkCode))
                {
                    _altDown = false;
                }

                if (!_winDown && !_altDown)
                {
                    _chordCandidate = false;
                    _nonModifierDuringChord = false;
                    _triggeredChord = false;
                    _suppressModifierRelease = false;
                    CancelPendingChord();
                }
            }
        }

        if (fireHotkey)
        {
            InvokeHotkeyPressed();
        }

        return suppress
            ? new IntPtr(1)
            : NativeMethods.CallNextHookEx(_hookHandle, nCode, wParam, lParam);
    }

    private void StartPendingChord()
    {
        _chordCandidate = true;
        _nonModifierDuringChord = false;
        var version = ++_timerVersion;

        _triggerTimer?.Dispose();
        _triggerTimer = new Timer(_ => CompletePendingChord(version), null, ChordDebounceMs, Timeout.Infinite);
    }

    private void CancelPendingChord()
    {
        _timerVersion++;
        _triggerTimer?.Change(Timeout.Infinite, Timeout.Infinite);
    }

    private void CompletePendingChord(int version)
    {
        var shouldTrigger = false;

        lock (_gate)
        {
            if (version == _timerVersion &&
                _chordCandidate &&
                _winDown &&
                _altDown &&
                !_nonModifierDuringChord &&
                !_triggeredChord)
            {
                MarkChordTriggered();
                shouldTrigger = true;
            }
        }

        if (!shouldTrigger)
        {
            return;
        }

        InvokeHotkeyPressed();
    }

    private void MarkChordTriggered()
    {
        _triggeredChord = true;
        _suppressModifierRelease = true;
        CancelPendingChord();
    }

    private void InvokeHotkeyPressed()
    {
        try
        {
            AppLog.Info("Global hotkey pressed.");
            HotkeyPressed?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception ex)
        {
            AppLog.Error(ex, "Global hotkey handler failed.");
            Debug.WriteLine(ex);
        }
    }

    private static bool IsWinKey(uint vkCode)
    {
        return vkCode is NativeMethods.VK_LWIN or NativeMethods.VK_RWIN;
    }

    private static bool IsAltKey(uint vkCode)
    {
        return vkCode is NativeMethods.VK_MENU or NativeMethods.VK_LMENU or NativeMethods.VK_RMENU;
    }
}
