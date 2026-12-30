# Publishing to NuGet

The package is [CoxProgramming.CSV](https://www.nuget.org/packages/CoxProgramming.CSV).

1. Raise `<Version>` in `CSV/CSV.csproj`, and say what changed in `<PackageReleaseNotes>`. A version can be published only
   once, and it can't be replaced afterwards.
2. Run the tests, then build the package:

   ```
   dotnet test CSV.Tests
   dotnet pack CSV -c Release -o artifacts
   ```

3. Sign in to [nuget.org](https://www.nuget.org/packages/manage/upload), and upload
   `artifacts/CoxProgramming.CSV.<version>.nupkg`. Check the details, then **Submit**. This way needs no API key.
4. NuGet checks the package before listing it, which usually takes a few minutes.
5. Tag the commit with the version, and push the tag:

   ```
   git tag 1.2.3
   git push origin 1.2.3
   ```
