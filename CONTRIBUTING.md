# Contributing to Windows 11 Jump List Customizer

Thank you for your interest in contributing!

## How to Contribute

1. Fork the repository and create a branch for your change.
2. Make your edits in `src/`.
3. Build locally on Windows 11 with:
   ```powershell
   .\build.ps1
   ```
4. Test both the portable executable (`release\JumpListCustomizer-1.0.0-portable.exe`) and the installer (`release\JumpListCustomizer-Setup-1.0.0.exe`).
5. Open a pull request describing what you changed and why.

## Guidelines

- Keep the project dependency-free so it compiles cleanly with the built-in Windows `.NET Framework 4.x` compiler (`csc.exe`).
- Avoid writing runtime files into the application's directory; store user data in `%APPDATA%\JumpListCustomizer`.
- Ensure UI changes work cleanly in both Light and Dark mode and at high DPI scaling (100%–175%).

## Contact

For questions or bug reports, open a GitHub Issue or email **James Savoie** at [james.savoie+support@gmail.com](mailto:james.savoie+support@gmail.com).
