Assignment 2 - Project Management System

Tech Stack
- Backend: .NET 8, EF Core (SQLite by default; InMemory supported), JWT Auth
- Frontend: React + TypeScript (Vite-style), React Router, Axios

Run backend
- cd "/home/hardikahuja/PLC/Assignment 2/Backend"
- dotnet restore
- # Optionally set: JWT_SECRET, USE_INMEMORY=true
- DOTNET_URLS=http://localhost:5088 dotnet run

Run frontend
- cd "/home/hardikahuja/PLC/Assignment 2/Frontend"
- npm install
- npm run dev

API base: http://localhost:5088/api/v1
Auth: POST /auth/register, POST /auth/login
Projects: GET/POST/DELETE /projects
Tasks: GET/POST /projects/{id}/tasks; PUT/DELETE /projects/{id}/tasks/{taskId}
Scheduler: POST /projects/{projectId}/schedule
