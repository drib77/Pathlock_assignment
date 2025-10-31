Assignment 1 - Task Manager (Full-Stack)

This project contains a .NET 8 Minimal API backend and a React + TypeScript (Vite) frontend.

Prerequisites:
- .NET 8 SDK
- Node.js 18+ and npm

Run backend:
- cd "Assignment 1/Backend"
- dotnet restore
- DOTNET_URLS=http://localhost:5099 dotnet run

Run frontend:
- cd "Assignment 1/Frontend"
- npm install
- npm run dev

API:
- GET /tasks
- POST /tasks { description: string }
- PUT /tasks/{id}/toggle
- DELETE /tasks/{id}
