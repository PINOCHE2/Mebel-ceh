@echo off
rem Renders every .puml from puml\ into png\ using the local PlantUML jar.
chcp 65001 >nul
set "ROOT=%~dp0.."
set "JAR=%ROOT%\tools\cache\bin\plantuml.jar"

if not exist "%JAR%" (
    echo PlantUML not found:
    echo   %JAR%
    pause
    exit /b 1
)

for %%f in ("%~dp0puml\*.puml") do (
    echo Rendering %%~nxf ...
    java -jar "%JAR%" -tpng -charset UTF-8 -o "%~dp0png" "%%f"
)

echo.
echo Done. Images are in: %~dp0png
pause
