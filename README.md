# UniManage — University Management System

![ASP.NET Core](https://img.shields.io/badge/ASP.NET_Core-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)
![C#](https://img.shields.io/badge/C%23-239120?style=for-the-badge&logo=csharp&logoColor=white)
![SQL Server](https://img.shields.io/badge/SQL_Server-CC2927?style=for-the-badge&logo=microsoftsqlserver&logoColor=white)
![IIS](https://img.shields.io/badge/IIS-0078D4?style=for-the-badge&logo=microsoft&logoColor=white)
![License: MIT](https://img.shields.io/badge/License-MIT-yellow?style=for-the-badge)

A web-based university management system built with **ASP.NET** and **SQL Server**, designed to streamline administrative and academic operations across a university.

---

## Tech Stack

| Layer | Technology |
|-------|-----------|
| Backend | ASP.NET (C#) |
| Database | SQL Server |
| Web Server | IIS (via `web.config`) |
| IDE | Visual Studio (`.slnx` solution) |

---

## Features

- Student registration and profile management
- Course and module management
- Enrollment handling
- Faculty / lecturer management
- Academic records and results tracking
- Role-based access (Admin, Lecturer, Student)

> **Note:** Update this section to reflect the actual modules implemented in the project.

---

## Prerequisites

- [Visual Studio 2022+](https://visualstudio.microsoft.com/) (with ASP.NET workload)
- [SQL Server 2019+](https://www.microsoft.com/en-us/sql-server/sql-server-downloads) or SQL Server Express
- [SQL Server Management Studio (SSMS)](https://learn.microsoft.com/en-us/sql/ssms/download-sql-server-management-studio-ssms) — for importing the database
- IIS or IIS Express (bundled with Visual Studio)

---

## Getting Started

### 1. Clone the repository

```bash
git clone https://github.com/Binidu01/Uni-Management.git
cd Uni-Management
```

### 2. Restore the database

The database backup is provided as `UniManageDB.bacpac`.

1. Open **SSMS** and connect to your SQL Server instance.
2. Right-click **Databases** → **Import Data-tier Application**.
3. Select `UniManageDB.bacpac` and follow the wizard to restore.
4. Note the restored database name (default: `UniManageDB`).

### 3. Configure the connection string

Open `UniManage/appsettings.json` and update the connection string to point to your SQL Server instance:

```json
"ConnectionStrings": {
  "UniManageDB": "Server=YOUR_SERVER;Database=UniManageDB;Trusted_Connection=True;"
}
```

### 4. Open the solution

Open `UniManage.slnx` in **Visual Studio 2022+**, restore NuGet packages, then build and run (`F5`).

The application will launch via IIS Express in your browser.

---

## Project Structure

```
Uni-Management/
├── UniManage/          # Main ASP.NET web application
├── UniManage.slnx      # Visual Studio solution file
├── UniManageDB.bacpac  # SQL Server database backup
├── web.config          # IIS server configuration
└── LICENSE
```

---

## Configuration Notes

The `web.config` at the root sets a maximum upload size of **100 MB** (`maxAllowedContentLength: 104857600`), which supports document and file uploads within the system.

---

## License

This project is licensed under the [MIT License](LICENSE).

---

## Author

**Binidu Ranasinghe** — [@Binidu01](https://github.com/Binidu01)
