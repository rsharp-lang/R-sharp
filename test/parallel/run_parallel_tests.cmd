@echo off
rem ============================================================
rem R# IPC 并行计算回归测试运行器（Windows）
rem
rem 用法：
rem   run_parallel_tests.cmd                 :: 运行全部 *_test.R
rem   run_parallel_tests.cmd basic           :: 只运行文件名包含 basic 的用例
rem
rem 环境变量：
rem   RSCRIPT_HOME   R# 运行时目录，默认 ..\..\App\net10.0
rem   TEST_TIMEOUT   单个用例的超时秒数，默认 1800
rem
rem 前置：
rem   dotnet build "G:\GCModeller\src\R-sharp\R_system.NET5.slnx" -c Rsharp_app_release -p:Platform=x64
rem ============================================================

setlocal

set "HERE=%~dp0"
set "FILTER=%~1"

powershell -NoProfile -ExecutionPolicy Bypass -File "%HERE%run_parallel_tests.ps1" -Filter "%FILTER%"
set "RC=%ERRORLEVEL%"

endlocal & exit /b %RC%
