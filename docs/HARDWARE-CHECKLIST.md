# TwoEars hardware check

Use this checklist with the current self-contained build at:

`D:\TwoEars\artifacts\publish\TwoEars-win-x64.exe`

Close any older TwoEars window first, then double-click the EXE. It does not need a separate .NET installation.

## Before starting

- Connect and enable two different Windows audio outputs. Pair Bluetooth devices in Windows Settings first.
- Note which output is the current Windows default.
- In TwoEars, choose a first device and a different second device.

## Check the first device

1. Choose a system speaker that is **not** the current Windows default as First device.
2. Choose another active output as Second device.
3. Press **Start** and play audio from a normal desktop app.
4. Confirm that you hear audio from both the selected first device and the second device.
5. Repeat with the current Windows default as First device.

## Check the second-device volume

While audio is playing, move the second-device slider to 0, about 50, and 100. Confirm the copied audio changes on the second device and that the source device's volume is not changed by the slider.

## Check Windows output restoration

Press **Stop** and check Windows Sound Settings to see whether the previous default output is restored. Start again, close TwoEars while playing, and check restoration after exit. If you manually change the Windows output while TwoEars is playing, note which output remains after stopping.

## Check delay and stability

Play a short, clear sound and compare the wired/USB and Bluetooth combinations you use. Bluetooth can add its own delay; record which devices seem synchronized and which do not. The app requests short buffers but cannot guarantee zero delay.

Stop playback, disconnect and reconnect the second device, then use **Refresh devices**. Confirm the device list updates. Do not unplug a device during playback as part of this check; disconnect handling is a later gate.

## Report back

Send the First and Second device names, whether each test passed, whether Windows restored its prior output, and any delay or error message. Do not report “zero delay” unless you measured it.
