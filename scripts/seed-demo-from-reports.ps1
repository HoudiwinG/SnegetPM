# Засев демо-данных из отчётов testworks.
# Требует запущенный Postgres на localhost:5453.
dotnet run --project "$PSScriptRoot\DemoSeed\DemoSeed.csproj" -c Release
