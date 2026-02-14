# Simple ERP System

## How to Run the Project

1. Clone the repository:
   git clone https://github.com/Amira-9/SimpleERPTask.git

2. Open the solution file (.sln) in Visual Studio 2022.

3. Open SQL Server Management Studio (SSMS) and connect to:
   (localdb)\MSSQLLocalDB

4. Run the provided SQL script to create the database:
   SimpleERPDatabase

5. Make sure the connection string in App.config is:

   Data Source=(localdb)\MSSQLLocalDB;
   Initial Catalog=SimpleERPDatabase;
   Integrated Security=True

6. Press F5 to run the project.

---

Requirements:
- Visual Studio 2022
- .NET Framework 4.8.1
- SQL Server LocalDB
