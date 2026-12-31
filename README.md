<div align="center">
  <img src="Assets/Zakarni.svg" alt="Zakarni Logo" width="120" height="120" />
  
  # Zakarni (ذكرني)

  **A modern, beautiful, and feature-rich Islamic companion app for Windows.**

  [![Platform](https://img.shields.io/badge/Platform-Windows%2010%20%7C%2011-0078D7?logo=windows&style=for-the-badge)](https://microsoft.com/windows)
  [![Framework](https://img.shields.io/badge/Framework-WinUI%203%20%7C%20.NET%208-512BD4?logo=dotnet&style=for-the-badge)](https://learn.microsoft.com/windows/apps/winui/winui3/)
  [![Architecture](https://img.shields.io/badge/Architecture-MVVM-FF4081?style=for-the-badge)]()
  [![Language](https://img.shields.io/badge/Language-C%23-239120?logo=csharp&style=for-the-badge)](https://docs.microsoft.com/en-us/dotnet/csharp/)

  <p align="center">
    <a href="#features">Features</a> •
    <a href="#installation">Installation</a> •
    <a href="#screenshots">Screenshots</a> •
    <a href="#tech-stack">Tech Stack</a>
  </p>
</div> 

---

## ✨ Overview

**Zakarni** is a beautifully designed Windows desktop application crafted to help Muslims stay connected with their faith throughout their daily lives. Built with the latest WinUI 3 framework and .NET 8, it offers a seamless, native, and highly performant experience. 

Whether you need precise prayer times, a quick way to read the Quran, daily Athkar, or a non-intrusive floating widget to keep track of the next prayer, Zakarni has you covered in a luxurious and modern UI.

## 🚀 Features

* 🕌 **Accurate Prayer Times:** Automatically calculates prayer times based on your geographical location with support for various calculation methods and Madhabs.
* ⏱️ **Floating Widget & System Tray:** A small widget shows the next prayer and the time left, and opens up now and then to show a thikr or dua. The app keeps running quietly in the system tray.
* 📖 **Quran Reader (المصحف):** Read the Holy Quran seamlessly within the app with a dedicated reading mode.
* 📿 **Daily Athkar (الأذكار):** Access morning, evening, and post-prayer supplications easily.
* ✅ **Islamic Task Manager:** Keep track of your daily religious goals and habits.
* 🔔 **Adhan & Notifications:** Audio Adhan alerts and desktop notifications before and at prayer times.
* 🌓 **A Living Sky:** The app and widget show a realistic sky that follows the sun and moon where you are, with light and dark themes for the other pages.
* 🌍 **Bilingual Support:** Fully localized in Arabic (RTL) and English (LTR), and you can switch without restarting.

## 📸 Screenshots

| Today | Today in Arabic |
|:---:|:---:|
| <img src="data/Dashboard.png" alt="Today page at sunset, in English" /> | <img src="data/Dashboard%20Arabic.png" alt="Today page in the morning, in Arabic" /> |

| Quran | Athkar |
|:---:|:---:|
| <img src="data/Quran%20Reader.png" alt="Quran page" /> | <img src="data/Athkar.png" alt="Athkar page" /> |

| Floating widget | Settings |
|:---:|:---:|
| <img src="data/Widget.png" alt="Widget closed, and open to show a thikr" /><br/><img src="data/Widget%20Arabic.png" alt="The same widget in Arabic" /> | <img src="data/Settings.png" alt="Settings page" /> |

## 🛠️ Tech Stack

* **Framework:** [WinUI 3 (Windows App SDK)](https://learn.microsoft.com/windows/apps/winui/winui3/)
* **Runtime:** [.NET 8.0](https://dotnet.microsoft.com/)
* **Language:** C# 12
* **Architecture:** MVVM (Model-View-ViewModel) via `CommunityToolkit.Mvvm`
* **Dependency Injection:** `Microsoft.Extensions.DependencyInjection`
* **Key Libraries:**
  * `ComputeSharp` (Draws the sky on the graphics card)
  * `H.NotifyIcon` (For System Tray functionality)
  * `Adhan.cs` (For prayer time calculations)

### Prerequisites
* Windows 10 (Version 1809 or later) or Windows 11.

### How to Download
1. Open the [latest release](https://github.com/refa3ydev-dotNet/Zakarni/releases/latest).
2. Download the `Zakarni-Setup` file and run it. It installs over an older version and keeps your settings.
