### Container image

The generated project uses [.NET SDK container publishing](https://learn.microsoft.com/en-us/dotnet/core/containers/sdk-publish), so it does not need a `Dockerfile`. To compile the endpoint in `Release` mode and build the container image, run the following command in the directory that contains the endpoint's `.csproj` file:

snippet: docker-build

By default, this command pushes the image to the local Docker daemon and names it after the project in lowercase, for example `myendpoint`. The image is based on the `mcr.microsoft.com/dotnet/runtime` image that matches the project's target framework, such as `mcr.microsoft.com/dotnet/runtime:10.0`. It contains the published endpoint and the `license.xml` file, and it starts the endpoint when the container runs.

To change the image name, tags, or base image, set MSBuild properties such as `ContainerRepository`, `ContainerImageTags`, and `ContainerBaseImage` in the project file. The .NET SDK container publishing documentation linked above lists the available properties.
