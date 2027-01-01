# ADR 0001: Use .NET on Azure

- **Status:** accepted
- **Date:** 2026-12-31

## Context

The first design used AWS, with TypeScript for the API and a Python service for AI. The repository had only setup files, so a change was still cheap.

The product also changed. The hardest part is now reading a child's handwriting from a photo of a paper worksheet. The math itself needs no AI.

## Decision

- Write the backend in C# with ASP.NET Core on .NET 10.
- Run it on Azure: Container Apps, Azure SQL, Blob Storage and Application Insights.
- Use Azure Content Understanding to read handwriting, and a small GPT model in Microsoft Foundry to write word problems.
- Keep React and TypeScript for the web app.
- Describe the Azure resources with Bicep.

## Why

- This is a portfolio project, and it should show .NET and Azure skills.
- One backend language is simpler than two. There is no Python service to deploy and keep in sync.
- Content Understanding has a stable .NET package, can return a confidence score, and runs in Australia East, which is close to New Zealand.

## Results of this choice

- The AWS CDK, Lambda, Cognito, DynamoDB, Bedrock and Python parts of the old design are gone.
- SymPy is not needed. Year 6 and Year 7 number questions are simple enough for plain C#.
- Payments and quotas are not part of the plan now.
- **Risk:** we do not know yet how well Content Understanding reads children's handwriting. Phase 1 tests this first. If it is not good enough, only the reading part changes.
