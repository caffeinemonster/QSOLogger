@echo off
rem Builds the installers into installer\Output. Double-click to run.
cd /d "%~dp0.."
if exist publish rmdir /s /q publish
if not exist installer\Output mkdir installer\Output

echo === Publishing the app (testers will not need .NET)
dotnet publish QsoLogger.App\QsoLogger.App.csproj -c Release -r win-x64 --self-contained -o publish || goto failed

echo === Building the MSI
dotnet build installer\msi\QsoLogger.Msi.wixproj -c Release -o installer\Output || goto failed

set "ISCC=%ProgramFiles(x86)%\Inno Setup 6\ISCC.exe"
if exist "%ISCC%" (
  echo === Building setup.exe
  "%ISCC%" installer\QsoLogger.iss || goto failed
) else (
  echo Inno Setup 6 not found, so only the MSI was built.
)
echo.
echo Done. See installer\Output
pause
exit /b 0

:failed
echo.
echo Build failed. Copy the red error lines above.
pause
exit /b 1
