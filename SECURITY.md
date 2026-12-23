# Security Policy

## Win32 API transparency

Because input utilities are often scrutinized by antivirus tools and users, this project keeps its OS surface minimal and readable:

- `SetWindowsHookEx(WH_KEYBOARD_LL)` in `src/GFNKeepAlive/Core/HotkeyHook.cs` inspects only `VK_F8` (`0x77`) and always forwards events via `CallNextHookEx`. No other key codes are read, stored, or transmitted.
- `SendInput` in `src/GFNKeepAlive/Interop/Win32.cs` sends only `MOUSEEVENTF_MOVE` relative deltas.
- `OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION)` and `QueryFullProcessImageName` in `src/GFNKeepAlive/Core/GfnWindow.cs` read only the foreground executable filename to check whether GeForce NOW is focused.
- The application makes zero network requests.

## Reporting a vulnerability

If you find a security issue, please open a private security advisory on GitHub rather than a public issue.
