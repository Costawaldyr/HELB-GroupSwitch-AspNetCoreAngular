@echo off
REM Start the GroupSwitch project from the project root.
REM Works after a fresh download from git, no bin, obj or node_modules folders.
REM
REM Two windows will open:
REM   - "Backend"  : the API         http://localhost:5254
REM   - "Frontend" : the Angular app http://localhost:4200
REM
REM To stop a program: click in its window and press Ctrl+C
REM and answer Y if asked "Terminate batch job", then close the window.
REM Each window stays open, so you can read the logs and errors.
REM
REM Do not write a closing parenthesis in an echo inside an if block,
REM it would end the block too early.

echo ==========================================
echo   GroupSwitch - starting the project
echo ==========================================
echo.

REM Backend: restore the NuGet packages only if they were never restored
if exist backend\GroupSwitch.Api\obj\project.assets.json (
    echo [1/2] NuGet packages found, starting the backend on port 5254...
    start "Backend" cmd /k "cd backend\GroupSwitch.Api && dotnet run --launch-profile http"
) else (
    echo [1/2] NuGet packages not found, restoring then starting the backend on port 5254...
    start "Backend" cmd /k "cd backend && dotnet restore backend.sln && cd GroupSwitch.Api && dotnet run --launch-profile http"
)

REM Frontend: install the npm packages only if node_modules does not exist
if exist frontend\node_modules (
    echo [2/2] node_modules found, starting the frontend on port 4200...
    start "Frontend" cmd /k "cd frontend && npm start"
) else (
    echo [2/2] node_modules not found, running npm install then starting the frontend on port 4200...
    start "Frontend" cmd /k "cd frontend && npm install && npm start"
)

echo.
echo Both windows are opening. Wait a few seconds, then open:
echo   http://localhost:4200
echo.
echo To stop: click in each window, press Ctrl+C, then close it.
echo.
pause
