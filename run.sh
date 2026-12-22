#!/bin/bash
# Start the GroupSwitch project from the project root.
# Works after a fresh download from git, no bin, obj or node_modules folders.
#
# Backend  : the API         http://localhost:5254, runs in the background
# Frontend : the Angular app http://localhost:4200, runs in this terminal
#
# To stop the frontend: press Ctrl+C in this terminal.
# To stop the backend : run  pkill -f GroupSwitch.Api  (or close the terminal)

echo "=========================================="
echo "  GroupSwitch - starting the project"
echo "=========================================="
echo

# Backend: restore the NuGet packages only if they were never restored
cd backend
if [ ! -f GroupSwitch.Api/obj/project.assets.json ]; then
    echo "[1/2] NuGet packages not found, restoring..."
    dotnet restore backend.sln
fi
echo "[1/2] Starting the backend on port 5254..."
cd GroupSwitch.Api
dotnet run --launch-profile http &
cd ../..

# Frontend: install the npm packages only if node_modules does not exist
cd frontend
if [ ! -d node_modules ]; then
    echo "[2/2] node_modules not found, running npm install..."
    npm install
fi
echo "[2/2] Starting the frontend on port 4200..."
echo
echo "To stop the frontend: press Ctrl+C."
echo "To stop the backend : run  pkill -f GroupSwitch.Api"
echo
npm start
