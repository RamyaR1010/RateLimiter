#!/bin/bash
# Quick start script for Rate Limiter with Redis
# Usage: ./run-with-redis.sh [start|stop|restart|logs|test]

set -e

CONTAINER_NAME="ratelimiter-redis"
COMMANDER_NAME="redis-commander"
PROJECT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"

# Colors for output
GREEN='\033[0;32m'
BLUE='\033[0;34m'
YELLOW='\033[1;33m'
RED='\033[0;31m'
NC='\033[0m' # No Color

print_header() {
  echo -e "${BLUE}===============================================${NC}"
  echo -e "${BLUE}$1${NC}"
  echo -e "${BLUE}===============================================${NC}"
}

print_success() {
  echo -e "${GREEN}✓ $1${NC}"
}

print_error() {
  echo -e "${RED}✗ $1${NC}"
}

print_info() {
  echo -e "${YELLOW}ℹ $1${NC}"
}

start_redis() {
  print_header "Starting Redis and Redis Commander..."

  if command -v docker-compose &> /dev/null; then
	docker-compose up -d
	print_success "Docker Compose started successfully"
  elif command -v docker &> /dev/null; then
	docker run -d \
	  -p 6379:6379 \
	  --name $CONTAINER_NAME \
	  redis:7-alpine
	docker run -d \
	  -p 8081:8081 \
	  --name $COMMANDER_NAME \
	  -e REDIS_HOSTS=local:$CONTAINER_NAME:6379 \
	  --link $CONTAINER_NAME \
	  rediscommander/redis-commander:latest
	print_success "Docker containers started"
  else
	print_error "Docker not found. Please install Docker or use docker-compose."
	exit 1
  fi

  print_info "Waiting for Redis to be ready..."
  sleep 3

  if redis-cli ping > /dev/null 2>&1; then
	print_success "Redis is running and responsive"
	print_info "Redis: localhost:6379"
	print_info "Redis Commander UI: http://localhost:8081"
  else
	print_error "Failed to connect to Redis"
	exit 1
  fi
}

stop_redis() {
  print_header "Stopping Redis..."

  if command -v docker-compose &> /dev/null; then
	docker-compose down
  else
	docker stop $CONTAINER_NAME 2>/dev/null || true
	docker rm $CONTAINER_NAME 2>/dev/null || true
	docker stop $COMMANDER_NAME 2>/dev/null || true
	docker rm $COMMANDER_NAME 2>/dev/null || true
  fi

  print_success "Redis stopped"
}

show_logs() {
  print_header "Redis Logs"

  if command -v docker-compose &> /dev/null; then
	docker-compose logs -f redis
  else
	docker logs -f $CONTAINER_NAME
  fi
}

test_redis() {
  print_header "Testing Redis Connection..."

  # Check Redis
  if redis-cli ping > /dev/null 2>&1; then
	print_success "Redis connection successful"
  else
	print_error "Cannot connect to Redis"
	exit 1
  fi

  # Check app
  print_info "Testing Rate Limiter API..."

  if command -v curl &> /dev/null; then
	response=$(curl -s -H "X-Client-ID: test-client" http://localhost:5271/api/test || echo "ERROR")

	if [[ $response == *"allowed"* ]]; then
	  print_success "API responding correctly"
	  echo "Response: $response"
	else
	  print_error "API test failed"
	fi
  else
	print_info "curl not found, skipping API test"
  fi
}

run_app() {
  print_header "Starting Rate Limiter with Redis..."

  # Check if Redis is running
  if ! redis-cli ping > /dev/null 2>&1; then
	print_info "Redis not running, starting it first..."
	start_redis
  fi

  print_info "Building application..."
  dotnet build -c Release

  print_info "Running application..."
  export ASPNETCORE_ENVIRONMENT=Production
  export Redis__Enabled=true
  export Redis__ConnectionString=localhost:6379

  dotnet run --configuration Release
}

case "${1:-start}" in
  start)
	start_redis
	echo ""
	print_info "Next steps:"
	echo "  1. Run: dotnet run"
	echo "  2. Test: $0 test"
	echo "  3. Monitor: $0 logs"
	echo "  4. UI: http://localhost:8081"
	;;
  stop)
	stop_redis
	;;
  restart)
	stop_redis
	sleep 1
	start_redis
	;;
  logs)
	show_logs
	;;
  test)
	test_redis
	;;
  run)
	run_app
	;;
  *)
	print_header "Usage"
	echo "  $0 start     - Start Redis"
	echo "  $0 stop      - Stop Redis"
	echo "  $0 restart   - Restart Redis"
	echo "  $0 logs      - Show Redis logs"
	echo "  $0 test      - Test Redis and API"
	echo "  $0 run       - Start Redis and run app"
	exit 1
	;;
esac
