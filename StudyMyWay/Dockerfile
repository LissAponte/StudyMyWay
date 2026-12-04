# Builds StudyMyWay into a container image that any Docker host can run
# (Render, Railway, Fly.io, Azure Container Apps, a VPS...).
#
# Build:  docker build -t studymyway .          (run from this folder, next to StudyMyWay.sln)
# Run:    docker run -p 8080:8080 ^
#           -e ConnectionStrings__MongoDb="<your Atlas connection string>" ^
#           -e Email__SmtpUser="<gmail address>" -e Email__SmtpPassword="<app password>" ^
#           studymyway
# Then open http://localhost:8080

# ---------- Stage 1: build and publish ----------
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy only the project files first and restore, so Docker can reuse the downloaded
# packages when only your code changes. nuget.docker.config pulls every package from
# nuget.org (your own nuget.config limits sources in a way that only fits your PC).
COPY nuget.docker.config ./
COPY StudyMyWay/StudyMyWay/StudyMyWay.csproj StudyMyWay/StudyMyWay/
COPY StudyMyWay/StudyMyWay.Client/StudyMyWay.Client.csproj StudyMyWay/StudyMyWay.Client/
RUN dotnet restore StudyMyWay/StudyMyWay/StudyMyWay.csproj --configfile nuget.docker.config

# Now the rest of the code, then publish the server project (it includes the Client project).
COPY StudyMyWay/StudyMyWay/ StudyMyWay/StudyMyWay/
COPY StudyMyWay/StudyMyWay.Client/ StudyMyWay/StudyMyWay.Client/
RUN dotnet publish StudyMyWay/StudyMyWay/StudyMyWay.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false

# ---------- Stage 2: the small image that actually runs ----------
FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /app/publish .

# Production mode: friendly error page, no detailed errors, and the email check in Program.cs.
ENV ASPNETCORE_ENVIRONMENT=Production
# The app listens on port 8080 inside the container. Most hosts detect this or let you set it.
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

# Run as the image's built-in non-admin user.
USER app
ENTRYPOINT ["dotnet", "StudyMyWay.dll"]
