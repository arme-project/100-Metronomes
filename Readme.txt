100 Metronomes
==============

Play
----
Open Assets/Scenes/StartMenu.unity in Unity 6000.4.5f1 and enter Play Mode.
The Windows build can also be run from Builds/Windows/100 Metronomes.exe.
Keep the executable and its neighbouring files and folders together.

Press Start. The 99 instruments on the tiers begin at independent tempos.
Left-click anywhere in the Game view to move the centre pendulum. Each click
makes one strike and releases one swing. The second click establishes a tempo.
Try clicking every half second for 10 to 12 seconds, then change speed or stop.
The ensemble learns the rhythm, lines up its swings and gradually drifts apart
when you pause. The centre waits at the end of its swing for your next click.
Each amber bulb flashes on its own tick. The centre bulb flashes only when
you click. As the pendulums align, their lights blink together.
There is no timer, score, separate guide or microphone input.
Stop Play Mode or press Alt+F4 in the Windows player to finish.

Inspector
---------
Select "100 Metronomes" in the Hierarchy and open Metronome Hall.
Set the starting tempo range and seed before pressing Start. The defaults
give the other instruments tempos between 62 and 146 BPM. Your own clicks
can be slower or faster. The input targets 30 to 300 BPM and ignores
accidental repeat clicks less than 180 milliseconds apart.

Under Response to clicks, type an Alpha Level between 0 and 1 to control how
strongly the 99 pendulums correct their timing toward your clicks. The former
Low, Medium and High settings correspond to 0.01, 0.05 and 0.10. The default
is 0.05. Try 0.0375 for a gentler response. At zero, the ensemble matches
your tempo without correcting the position of each swing. The centre always
responds directly to your clicks.

Response Seconds sets the time for regular tapping to reach the selected
strength (9 seconds by default). Swing Degrees sets arm travel on each side.

Under Return to chaos, Hold Beats sets the wait after your last click.
Drift Seconds sets how long the ensemble takes to return to individual tempos
after that wait. The default is 2.5 beats followed by 15 seconds of drift.
For a slower fade, try 4 beats and 25 seconds. At 120 BPM that gives a
2-second hold, then the instruments gradually separate over 25 seconds.
You can edit these values during play. Changing Drift Seconds adjusts the
remaining drift speed. Resume tapping to draw the pendulums back together.

Voice Variation at zero gives the whole ensemble one tick/tock pair.
The default keeps 64 maple voices and distributes 23 walnut and 12 brighter
brass voices around the hall. The centre has its own voice. Player Volume
and Ensemble Volume let you balance the two independently.

Under Tick lights, Bulb Brightness adjusts the glow on all 100 instruments.
Set it to zero to disable the flashes. Flash Seconds sets the time from
each strike until its bulb goes dark (0.14 seconds by default). Both controls
work during play. Muting the sound leaves the lights active.

Project layout
--------------
Assets/Scenes/StartMenu.unity is the only build scene. It contains the
camera, audio listener and controller. The stage is generated from code.
In Play Mode, expand Concert stage under 100 Metronomes to inspect the
player, individual tier seats and their pendulums.

Assets/Metronomes/
  MetronomeHall.cs    Mouse input, Inspector settings and swing animation
  Timing/             Independent clocks, tap tracking, phase and bulb timing
  Audio/              Tick synthesis and stereo mixing on the audio thread
  Instrument/         Shared case and pendulum meshes, brasswork and scales
  Stage/              Seating layout, risers, materials and lighting shaders
  Presentation/       Start screen

Tests/Timing/Run.ps1 runs the clock tests on Windows using Unity's bundled
Mono compiler. Run it from PowerShell with Unity installed under Unity Hub.
The suite checks free motion, beat counts, click filtering, tempo changes,
numeric alpha, frame rates, hold and drift timing, resuming taps and lights.

Archive/Study/ preserves the earlier experiment outside Unity's import path,
including the original assets, CSV records, package files and build scene list.
Keep this archive separate from the active Assets folder to avoid duplicate
asset identifiers. The local Windows build is ignored by Git and can be
regenerated from the Windows Build Profile using the single enabled scene.
