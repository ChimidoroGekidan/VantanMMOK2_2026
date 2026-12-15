Fusion Casual MMO - Batch Testing
------------------------------------

1. Create Windows build of the game
2. Copy .bat files from this folder to folder with the game build (.bat files should be next to "Fusion Casual MMO.exe")
3. "BatchStart-10Clients-Log1" will start 10 clients in a single process and output logs to Log1 file in the same folder.
4. To kill all "Fusion Casual MMO.exe" processes at once, start "BatchKillAll-FusionCasualMMO" script.

macOS
-----
1. Create macOS build of the game
2. Copy .command files from this folder to folder with the game build (.command files should be next to "Fusion Casual MMO.app")
3. Double-click "BatchStart-10Clients-Log1.command" (or run it from Terminal). It starts 2 instances with 5 clients each and outputs logs to Log1.log file in the same folder.
4. To kill all "Fusion Casual MMO" processes at once, start "BatchKillAll-FusionCasualMMO.command" script.

If a .command file does not start, make it executable with "chmod +x *.command" in Terminal.
If macOS blocks it as coming from an unidentified developer, right-click the file and choose Open.


To connect to a same session as batch clients start Fusion Casual MMO game with Room Name "BatchTest".
