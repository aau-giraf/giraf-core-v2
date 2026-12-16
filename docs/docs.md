# Documentation for giraf-core-v2

## Authentication & Authorization

Currently, this project uses the built in ASP.NET functionality for providing JWTs and auth. This is based on the already existing auth (at this project's creation) from FP and VTA. This however is not very secure and other solutions should potentially be explored and implemented, however this could lead to major changes on all apps and should therefore be discussed with the GIRAF project owner (nbhansen as of writing this). Should this not be an option, the current implementation uses symmetric keys, which is bad practice, and should instead be changed to an asymmetric solution. Additionally, how authentication happens between services (ex: communication between FP Backend and Core or FP Backend and AI) should be looked into.
For inspiration on other auth options see sections "Use standards" and "Standards" in the Microsoft documentation: [Inspiration for other auth methods](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/configure-jwt-bearer-authentication?view=aspnetcore-10.0)

## API

The Core API uses Minimal API.
EF Core has been used to interact with the database.

## CI/CD

NOTE: all CI/CD files can be found in `/.github` and `/scripts`.

The giraf-core-v2 project currently disallows commits directly to the `main` branch and any pull requests into `main` require a reviewer other than the PR creator.

Additionally, GitHub workflows have been setup which require PRs into `main` to build, have all tests pass, and also conform to the project formatting standards. The formatting standards can be found in `.editorconfig` and as of writing this, it is set to follow the C# standard, with the addon of treating unused imports as errors. This was enabled to ensure a structured project with consistent formatting and can easily be done by running `dotnet format` in your CLI.

To run these GitHub workflows deployments have been used to represent the `.env` variables needed to run all the tests. To access these, you need to be a repository administrator and can be found here: [giraf-core-v2 deployments](https://github.com/aau-giraf/giraf-core-v2/settings/environments)

## Naming Conventions

giraf-core-v2 also includes naming conventions, which can be found in `README.Naming.md`, these were included to try and keep naming somewhat consistent throughout the project, but are not strictly followed everywhere and therefore not included in the CI/CD checks.

## Legacy Endpoints

**What is Legacy Endpoints?**

Legacy endpoints is a way to connect the apps to core so that the rewriting work is minimal for the apps.

**Why does Foodplanner and VTA not just go straight to Core?** 

This is because it will be a lot of rewriting for the apps to switch to core, as they have to rewrite all the necessary endpoints at the same time to switch. By making Legacy endpoints it will be a tiny amount the apps have to rewrite to use core, and then they can one by one whenever they have time, switch from Legacy endpoints to Core endpoints.  

**Is Legacy endpoints permanent?**

No. They should only be used until the apps can switch to core.  

**Does Legacy endpoints work right now?**

Some does, but many are still needed for the apps to switch to them.

**Why does VTA have no Legacy endpoints?**

VTA has no legacy endpoints, given that they started a full rewrite of their backend, so we couldn’t add to it.  

**What should happen to Legacy endpoints?**

Currently the Legacy endpoints does not take auth into account, given that they call the core service. They should call the core endpoints instead. This was found out late in the project and is why it’s not done.  

