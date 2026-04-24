# 🎬 Movie Ranking System

A web-based Movie Ranking and Comparison System built using **ASP.NET Core MVC**.  
This application allows users to register, login, explore movies, compare results, and view rankings using machine learning-based predictions.

---

## 🚀 Features

- 🔐 User Authentication (Register & Login)
- 📊 Movie Ranking System
- ⚖️ Movie Comparison
- 🤖 ML-based Prediction Output
- 📈 Dashboard with Results
- 💾 Data stored using JSON / Excel
- 🎯 Clean MVC Architecture

---

## 🛠️ Tech Stack

- ASP.NET Core MVC (.NET)
- C#
- Razor Views
- Bootstrap (UI)
- ML.NET (for predictions)
- JSON & Excel (Data Storage)

---

## 📂 Project Structure


MovieRankingSystem/
│
├── Controllers/
│ ├── AccountController.cs
│ ├── HomeController.cs
│
├── Models/
│ ├── LoginViewModel.cs
│ ├── RegisterViewModel.cs
│ ├── MovieData.cs
│ ├── PredictionOutput.cs
│ └── ...
│
├── Services/
│ ├── AuthService.cs
│ └── ...
│
├── Views/
│ ├── Account/
│ │ ├── Login.cshtml
│ │ ├── Register.cshtml
│ │
│ ├── Home/
│ └── Shared/
│
├── Data/
│ ├── Movies Sample.xlsx
│ ├── users.json
│
├── wwwroot/
├── appsettings.json
└── Program.cs


---

## 🔐 Authentication Flow

1. User registers
2. Redirected to Login page
3. User logs in
4. Redirected to Dashboard

---

## 📸 Screenshots

### 🔑 Login Page
![Login](Screenshots/Login.PNG)

---

### 📝 Register Page
![Register](Screenshots/Register.PNG)

---

### 📊 Dashboard
![Dashboard](Screenshots/Dashboard.PNG)

---

### ⚖️ Compare Output
![Compare](Screenshots/CompareOutput.PNG)

---

### 📈 Prediction Output
![Output](Screenshots/Output.PNG)

---
