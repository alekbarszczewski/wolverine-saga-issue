.PHONY: dev prod codegen

dev:
	cd WebApplication1 && dotnet run --launch-profile Development

prod:
	cd WebApplication1 && dotnet run --launch-profile Production

codegen:
	cd WebApplication1 && dotnet run --launch-profile Codegen