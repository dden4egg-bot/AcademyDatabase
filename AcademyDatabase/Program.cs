using System;
using System.Data.SqlClient;

namespace AcademyDB
{
    class Program
    {
        // Рядок підключення до master (щоб створити базу)
        static string masterConnStr = "Data Source=(localdb)\\MSSQLLocalDB;Initial Catalog=master;Integrated Security=True";
        // Рядок підключення до нової бази Academy
        static string academyConnStr = "Data Source=(localdb)\\MSSQLLocalDB;Initial Catalog=Academy;Integrated Security=True";

        static void Main()
        {
            // 1. Створити базу даних, якщо не існує
            CreateDatabase();

            // 2. Створити таблиці
            CreateTables();

            // 3. Вставити тестові дані (якщо таблиці порожні)
            InsertTestData();

            // 4. Вивести дані з таблиць
            PrintAllData();

            Console.WriteLine("\nНатисніть будь-яку клавішу для виходу...");
            Console.ReadKey();
        }

        static void CreateDatabase()
        {
            string sql = @"
                IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = 'Academy')
                BEGIN
                    CREATE DATABASE Academy;
                END";
            ExecuteNonQuery(masterConnStr, sql);
            Console.WriteLine("✅ Базу даних 'Academy' створено (або вона вже існує).");
        }

        static void CreateTables()
        {
            string sql = @"
                USE Academy;

                -- Faculties
                IF OBJECT_ID('Faculties', 'U') IS NOT NULL DROP TABLE Faculties;
                CREATE TABLE Faculties
                (
                    Id   INT IDENTITY(1,1) PRIMARY KEY,
                    Name NVARCHAR(100) NOT NULL
                        CONSTRAINT UQ_Faculties_Name UNIQUE
                        CONSTRAINT CK_Faculties_Name_NotEmpty CHECK (LEN(Name) > 0)
                );

                -- Departments
                IF OBJECT_ID('Departments', 'U') IS NOT NULL DROP TABLE Departments;
                CREATE TABLE Departments
                (
                    Id         INT IDENTITY(1,1) PRIMARY KEY,
                    Financing  MONEY NOT NULL
                        CONSTRAINT DF_Departments_Financing DEFAULT 0
                        CONSTRAINT CK_Departments_Financing_NonNegative CHECK (Financing >= 0),
                    Name       NVARCHAR(100) NOT NULL
                        CONSTRAINT UQ_Departments_Name UNIQUE
                        CONSTRAINT CK_Departments_Name_NotEmpty CHECK (LEN(Name) > 0)
                );

                -- Groups
                IF OBJECT_ID('Groups', 'U') IS NOT NULL DROP TABLE Groups;
                CREATE TABLE Groups
                (
                    Id     INT IDENTITY(1,1) PRIMARY KEY,
                    Name   NVARCHAR(10) NOT NULL
                        CONSTRAINT UQ_Groups_Name UNIQUE
                        CONSTRAINT CK_Groups_Name_NotEmpty CHECK (LEN(Name) > 0),
                    Rating INT NOT NULL
                        CONSTRAINT CK_Groups_Rating_Range CHECK (Rating BETWEEN 0 AND 5),
                    Year   INT NOT NULL
                        CONSTRAINT CK_Groups_Year_Range CHECK (Year BETWEEN 1 AND 5)
                );

                -- Teachers
                IF OBJECT_ID('Teachers', 'U') IS NOT NULL DROP TABLE Teachers;
                CREATE TABLE Teachers
                (
                    Id               INT IDENTITY(1,1) PRIMARY KEY,
                    EmploymentDate   DATE NOT NULL
                        CONSTRAINT CK_Teachers_EmploymentDate_Min CHECK (EmploymentDate >= '1990-01-01'),
                    Name             NVARCHAR(MAX) NOT NULL
                        CONSTRAINT CK_Teachers_Name_NotEmpty CHECK (LEN(Name) > 0),
                    Premium          MONEY NOT NULL
                        CONSTRAINT DF_Teachers_Premium DEFAULT 0
                        CONSTRAINT CK_Teachers_Premium_NonNegative CHECK (Premium >= 0),
                    Salary           MONEY NOT NULL
                        CONSTRAINT CK_Teachers_Salary_Positive CHECK (Salary > 0),
                    Surname          NVARCHAR(MAX) NOT NULL
                        CONSTRAINT CK_Teachers_Surname_NotEmpty CHECK (LEN(Surname) > 0)
                );
            ";
            ExecuteNonQuery(academyConnStr, sql);
            Console.WriteLine("✅ Таблиці створено (або перестворено).");
        }

        static void InsertTestData()
        {
            // Перевіримо, чи є дані в таблиці Faculties
            string checkSql = "USE Academy; SELECT COUNT(*) FROM Faculties;";
            object count = ExecuteScalar(academyConnStr, checkSql);
            if (count != null && Convert.ToInt32(count) > 0)
            {
                Console.WriteLine("ℹ️ Тестові дані вже є, пропускаємо вставку.");
                return;
            }

            string insertSql = @"
                USE Academy;

                INSERT INTO Faculties (Name) VALUES 
                    ('Факультет інформаційних технологій'),
                    ('Факультет економіки'),
                    ('Факультет права');

                INSERT INTO Departments (Financing, Name) VALUES 
                    (100000, 'Кафедра комп''ютерних наук'),
                    (80000,  'Кафедра програмної інженерії'),
                    (120000, 'Кафедра кібербезпеки');

                INSERT INTO Groups (Name, Rating, Year) VALUES 
                    ('ІТ-101', 4, 1),
                    ('ІТ-202', 5, 2),
                    ('ЕК-301', 3, 3),
                    ('ПР-401', 4, 4);

                INSERT INTO Teachers (EmploymentDate, Name, Premium, Salary, Surname) VALUES 
                    ('2015-09-01', 'Олександр', 1500, 12000, 'Петренко'),
                    ('2018-02-15', 'Марина', 2000, 15000, 'Іваненко'),
                    ('2020-06-10', 'Сергій', 0, 10000, 'Сидоренко'),
                    ('2012-11-20', 'Олена', 2500, 18000, 'Коваленко');
            ";
            ExecuteNonQuery(academyConnStr, insertSql);
            Console.WriteLine("✅ Тестові дані вставлено.");
        }

        static void PrintAllData()
        {
            string sql = @"
                USE Academy;
                SELECT 'Faculties' AS TableName, Id, Name FROM Faculties;
                SELECT 'Departments' AS TableName, Id, Financing, Name FROM Departments;
                SELECT 'Groups' AS TableName, Id, Name, Rating, Year FROM Groups;
                SELECT 'Teachers' AS TableName, Id, EmploymentDate, Name, Premium, Salary, Surname FROM Teachers;
            ";
            using (var conn = new SqlConnection(academyConnStr))
            {
                conn.Open();
                // Оскільки кілька запитів, використовуємо SqlCommand з ExecuteReader і читаємо набори
                using (var cmd = new SqlCommand(sql, conn))
                using (var reader = cmd.ExecuteReader())
                {
                    do
                    {
                        if (reader.HasRows)
                        {
                            // Визначаємо назву таблиці з першої колонки
                            string tableName = reader.GetString(0);
                            Console.WriteLine($"\n📋 {tableName}:");
                            // Виводимо заголовки колонок
                            for (int i = 1; i < reader.FieldCount; i++)
                                Console.Write($"{reader.GetName(i),-15}");
                            Console.WriteLine();
                            // Виводимо рядки
                            while (reader.Read())
                            {
                                for (int i = 1; i < reader.FieldCount; i++)
                                    Console.Write($"{reader.GetValue(i),-15}");
                                Console.WriteLine();
                            }
                        }
                    } while (reader.NextResult());
                }
            }
        }

        // Допоміжні методи
        static void ExecuteNonQuery(string connStr, string sql)
        {
            using (var conn = new SqlConnection(connStr))
            {
                conn.Open();
                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.ExecuteNonQuery();
                }
            }
        }

        static object ExecuteScalar(string connStr, string sql)
        {
            using (var conn = new SqlConnection(connStr))
            {
                conn.Open();
                using (var cmd = new SqlCommand(sql, conn))
                {
                    return cmd.ExecuteScalar();
                }
            }
        }
    }
}