@echo off
setlocal
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (
  echo .NET Framework C# compiler not found.
  exit /b 1
)

if not exist "dist" mkdir "dist"
"%CSC%" /nologo /target:winexe /optimize+ /platform:anycpu ^
  /reference:System.dll /reference:System.Core.dll ^
  /reference:System.Drawing.dll /reference:System.Windows.Forms.dll ^
  /reference:System.Web.Extensions.dll ^
  /out:"dist\MECCHA_Lite_Configurator_v1.1.exe" ^
  "src\MecchaLiteConfigurator.cs"
exit /b %ERRORLEVEL%
