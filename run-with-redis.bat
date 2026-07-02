@echo off
REM Quick start script for Rate Limiter with Redis (Windows)
REM Usage: run-with-redis.bat [start|stop|restart|logs|test|run]

setlocal enabledelayedexpansion

set CONTAINER_NAME=ratelimiter-redis
set COMMANDER_NAME=redis-commander

if "%1"=="" (
	set ACTION=start
) else (
	set ACTION=%1
)

goto %ACTION%

:start
echo.
echo ===============================================
echo Starting Redis and Redis Commander...
echo ===============================================
echo.

REM Check if docker-compose exists
where docker-compose >nul 2>nul
if %ERRORLEVEL% EQU 0 (
	docker-compose up -d
	echo ^✓ Docker Compose started successfully
) else (
	REM Use docker directly
	where docker >nul 2>nul
	if %ERRORLEVEL% NEQ 0 (
		echo ^✗ Docker not found. Please install Docker.
		exit /b 1
	)

	docker run -d ^
	  -p 6379:6379 ^
	  --name %CONTAINER_NAME% ^
	  redis:7-alpine

	docker run -d ^
	  -p 8081:8081 ^
	  --name %COMMANDER_NAME% ^
	  -e REDIS_HOSTS=local:%CONTAINER_NAME%:6379 ^
	  --link %CONTAINER_NAME% ^
	  rediscommander/redis-commander:latest

	echo ^✓ Docker containers started
)

timeout /t 3 /nobreak

REM Test Redis connection
redis-cli ping >nul 2>nul
if %ERRORLEVEL% EQU 0 (
	echo ^✓ Redis is running and responsive
	echo.
	echo ℹ Redis: localhost:6379
	echo ℹ Redis Commander UI: http://localhost:8081
) else (
	echo ^✗ Failed to connect to Redis
	exit /b 1
)

echo.
echo Next steps:
echo   1. Run: dotnet run
echo   2. Test: run-with-redis.bat test
echo   3. Monitor: run-with-redis.bat logs
echo   4. UI: http://localhost:8081
goto end

:stop
echo.
echo ===============================================
echo Stopping Redis...
echo ===============================================
echo.

where docker-compose >nul 2>nul
if %ERRORLEVEL% EQU 0 (
	docker-compose down
) else (
	docker stop %CONTAINER_NAME% 2>nul
	docker rm %CONTAINER_NAME% 2>nul
	docker stop %COMMANDER_NAME% 2>nul
	docker rm %COMMANDER_NAME% 2>nul
)

echo ^✓ Redis stopped
goto end

:restart
call :stop
timeout /t 1 /nobreak
goto start

:logs
echo.
echo ===============================================
echo Redis Logs
echo ===============================================
echo.

where docker-compose >nul 2>nul
if %ERRORLEVEL% EQU 0 (
	docker-compose logs -f redis
) else (
	docker logs -f %CONTAINER_NAME%
)
goto end

:test
echo.
echo ===============================================
echo Testing Redis Connection...
echo ===============================================
echo.

redis-cli ping >nul 2>nul
if %ERRORLEVEL% EQU 0 (
	echo ^✓ Redis connection successful
) else (
	echo ^✗ Cannot connect to Redis
	exit /b 1
)

echo.
echo ℹ Testing Rate Limiter API...
REM Note: This requires curl, which is available in newer Windows 10+ versions

for /f "tokens=*" %%i in ('powershell -Command "(Invoke-WebRequest -Uri 'http://localhost:5271/api/test' -Headers @{'X-Client-ID'='test-client'} -ErrorAction SilentlyContinue).Content" 2^>nul') do set response=%%i

if not "!response!"=="" (
	echo ^✓ API responding correctly
	echo Response: !response!
) else (
	echo ℹ API test skipped (make sure app is running)
)

goto end

:run
echo.
echo ===============================================
echo Starting Rate Limiter with Redis...
echo ===============================================
echo.

REM Check if Redis is running
redis-cli ping >nul 2>nul
if %ERRORLEVEL% NEQ 0 (
	echo ℹ Redis not running, starting it first...
	call :start
)

echo ℹ Building application...
dotnet build -c Release

echo.
echo ℹ Running application...
setlocal enabledelayedexpansion
set ASPNETCORE_ENVIRONMENT=Production
set Redis__Enabled=true
set Redis__ConnectionString=localhost:6379

dotnet run --configuration Release
goto end

:usage
echo.
echo ===============================================
echo Rate Limiter Redis Startup Script
echo ===============================================
echo.
echo Usage: run-with-redis.bat [command]
echo.
echo Commands:
echo   start     - Start Redis (default)
echo   stop      - Stop Redis
echo   restart   - Restart Redis
echo   logs      - Show Redis logs
echo   test      - Test Redis and API
echo   run       - Start Redis and run app
echo.
exit /b 1

:end
endlocal
