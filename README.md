# Nightmare

A minimal screen dimmer for Windows 10 and 11. It dims every monitor below its hardware minimum, including notifications, menus and the cursor.

## Download

1. Open the [latest release](../../releases/latest) and click `Nightmare.zip`.
2. Right-click it and choose **Extract All**.
3. Double-click `Nightmare.exe`. There is nothing to install.

If Windows shows "Windows protected your PC", that's because the app isn't signed. Click **More info**, then **Run anyway**.

## Use

- Drag the slider to dim, from 0 to 85%.
- Click the number to turn dimming off, and again to return to your last level.
- The minus button hides Nightmare to the system tray and keeps the screen dimmed. To bring it back, open Nightmare again, click its moon in the tray, or press `Ctrl + Alt + W`.
- The X quits and restores the screen.

| Action | Default shortcut |
|---|---|
| On / off | `Ctrl + Alt + D` |
| Darker | `Ctrl + Alt + Down` |
| Brighter | `Ctrl + Alt + Up` |
| Show / hide | `Ctrl + Alt + W` |
| Quit | `Ctrl + Alt + S` |

To change one, open **Shortcuts**, click its keys and press new ones. Backspace clears it and Esc cancels. Changes save immediately.

## Build

Run `build.cmd`. It uses the compiler included in Windows and creates `bin\Release\Nightmare.exe`.

## Credits

Based on [OmniDim](https://github.com/ganeshpadavala/OmniDim-App), distributed under the MIT License.
