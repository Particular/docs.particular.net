### Dockerfile

This file contains the instructions for compiling the endpoint and creating the Docker image.

The endpoint will be hosted in a container that is based on the `mcr.microsoft.com/dotnet/core/runtime:6.0` image. After the image is built, it contains the compiled artifacts of the endpoint project and is configured to launch the endpoint when the container runs.

To compile the endpoint and build the Docker image, run the following command:

snippet: docker-build

This step compiles and publishes the endpoint in `Release` mode:

```
RUN dotnet publish -c Release -o /app
```

The compiled endpoint is then added to the Docker image, and the container is configured to start the endpoint when it runs:

```
COPY --from=build /app .
ENTRYPOINT ["dotnet", "MyEndpoint.dll"]
```
