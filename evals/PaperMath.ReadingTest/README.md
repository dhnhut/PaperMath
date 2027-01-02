# Handwriting reading test

This is phase 1 of the plan. It answers one question: how well does Azure read the answers that children write on paper?

The program makes Year 6 worksheets, sends photos of finished pages to Azure Content Understanding, and counts how many answers were read correctly.

## 1. Make the worksheets

Run every command from the repository root.

```bash
dotnet run --project evals/PaperMath.ReadingTest -- make evals/data 20
```

This writes `worksheets.pdf` and `answer-keys.pdf` to `evals/data`. Git ignores that folder. Each sheet has 16 different questions and 20 answer boxes.

Print the worksheets on A4 at 100% size, in black and white.

## 2. Collect about 20 finished pages

- Ask a parent before you use a child's page. Do not write names on the pages.
- Use different children, pens and pencils if you can.
- Wrong answers are fine. The test checks the reading, not the math.
- Take each photo from above, in good light. All four square codes must be visible.
- Put the photos in `evals/data/photos`. Never commit them.

## 3. Create the Azure resource

You need one Microsoft Foundry resource. The text reading in this test does not need a language model.

```bash
az login
az group create --name papermath-test --location australiaeast
az cognitiveservices account create --name <a-unique-name> --resource-group papermath-test \
  --location australiaeast --kind AIServices --sku S0 --custom-domain <a-unique-name>
az role assignment create --assignee "$(az ad signed-in-user show --query id --output tsv)" \
  --role "Cognitive Services User" \
  --scope "$(az cognitiveservices account show --name <a-unique-name> --resource-group papermath-test --query id --output tsv)"
```

The role can take a few minutes to start working. You pay for each page. Check the [price page](https://azure.microsoft.com/pricing/details/content-understanding/) first.

## 4. Read the photos

```bash
export CONTENT_UNDERSTANDING_ENDPOINT=https://<a-unique-name>.services.ai.azure.com/
dotnet run --project evals/PaperMath.ReadingTest -- read evals/data/photos
```

This writes `results.csv` next to the photos. The program deletes each result from Azure after it reads it.

## 5. Check the results and get the score

Open `results.csv` and compare the `read` column with the paper. Change only the `really_written` column:

- The reading is right: leave it empty.
- The reading is wrong: type what the child really wrote.
- The box on the paper is empty, but the program read something: type `none`.

Then run:

```bash
dotnet run --project evals/PaperMath.ReadingTest -- score evals/data/photos/results.csv
```

The score shows how many answers were read correctly for each topic. It also shows how often the app would need to ask the parent, for several confidence limits.

## 6. Clean up

```bash
az group delete --name papermath-test
```
