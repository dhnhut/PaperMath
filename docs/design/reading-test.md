# Phase 1: test the handwriting reading

Phase 1 answers one question: **can Azure AI read the numbers that a child writes on paper?**

Jira holds the status of each step. The result will be written at the end of this page.

## Why this comes first

PaperMath has two halves:

1. **Make the worksheet.** The parent picks a topic, and the app makes a sheet to print and an answer key.
2. **Mark the finished paper.** The child writes the answers, and the parent takes a photo. AI reads the answers, and normal code gives the score.

The first half is easy to build. The second half is the risk. If AI cannot read the child's answers, the app cannot mark them. So we test this part before we build the website.

Phase 1 has no website, no login and no word problems. The product uses these parts again:

| Made in phase 1                                               | How the product uses it                                                                  |
| ------------------------------------------------------------- | ---------------------------------------------------------------------------------------- |
| Code that makes Year 6 questions and the answer key           | The same code makes sheets when a parent picks a topic.                                  |
| The printed page, with answer boxes and a code in each corner | The codes tell the app which sheet is in the photo and where each answer is.             |
| Code that sends a photo to Azure and finds each answer        | The website calls the same code after the parent takes a photo.                          |
| The photos and the reading score                              | We run the same test again after each change, to see if the reading got better or worse. |

## The worksheet

There are 20 sheets for NZ Year 6, with different numbers. Each sheet is one A4 page with 16 questions and 20 answer boxes. Division questions have two boxes: one for the answer and one for the remainder. The test program makes the sheets and the answer keys.

| Topic                    | Questions on each sheet | Example from sheet Y6-01            |
| ------------------------ | ----------------------- | ----------------------------------- |
| Place value              | 4                       | Round 323,226 to the nearest 1,000. |
| Addition and subtraction | 4                       | 137,355 + 164,362 =                 |
| Multiplication           | 4                       | 386 × 24 =                          |
| Division with remainders | 4                       | 3,455 ÷ 6 =                         |

The number sizes follow the Ministry's [Year 6 guide for parents](https://www.education.govt.nz/parents-and-caregivers/schools-year-0-13/parent-portal/guide-for-the-new-zealand-curriculum-years-0-to-8/year-6-new-zealand-curriculum/maths-and-statistics-in-year-6): numbers up to a million, 542 × 12 and 1,283 ÷ 5. A [2026 topic list by Mathletics](https://marketing-cdn.3plearning.com/customer-resources/cad/apac/newzealand_curriculum_alignment_documents/nz_y6_scope_sequence_2026.pdf) gives the same examples and allows division of numbers with up to five digits. The maths part of the full 2026 curriculum text has not been checked yet.

### How to collect the pages

- Print on A4 at 100% size. Black and white is fine.
- Use different children, pens and pencils if you can.
- Wrong answers are fine. We test the reading, not the math.
- Take each photo from above, in good light. All four corner codes must be in the photo.

## How the test works

1. The program sends each photo to Azure Content Understanding.
2. Azure sends back the text it sees, with a confidence score for each word. A confidence score says how sure Azure is.
3. The program uses the four corner codes to find each answer box, even if the photo is turned or tilted.
4. It writes all the answers to a file called `results.csv`.
5. A person compares the file with the paper and corrects only the wrong readings.
6. The program counts how many answers were read correctly, in total and for each topic.

The commands are in the guide of the test program, `evals/PaperMath.ReadingTest/README.md`. It is on the `feat/reading-test` branch until that branch is merged. Azure charges for each page, so check the [price page](https://azure.microsoft.com/pricing/details/content-understanding/) first.

## How we decide

20 pages give about 400 answers. Two numbers matter most:

- **Wrong but not asked:** Azure read the answer wrong but was sure about it. This gives a child a wrong score, so it must be very low.
- **Asks the parent:** Azure was not sure, so the app asks the parent to check. This is safe, but too many questions make the app slow to use.

| Result                                       | What we do in phase 2                                                     |
| -------------------------------------------- | ------------------------------------------------------------------------- |
| Both numbers are good                        | Use this reading method in the MVP.                                       |
| One number is not good enough                | Change the answer boxes or try another AI model, then test again.         |
| The reading is still poor after a second try | In the MVP, the parent types the answers. Photo reading comes back later. |

**To decide:** what result is good enough? The suggestion is at most 1 wrong but not asked in 100 answers, and at most 2 questions to the parent for each page of 20 answers.

## Done when

- We know how many answers Azure reads correctly.
- We have chosen the reading method.

## Privacy

- Ask a parent before you use a child's page. Nobody writes a name on the sheet.
- This repository is public, so never put photos here. Keep them in a private place.
- The program deletes each result from Azure after it reads it.

## Decisions

- **2 January 2027:** the curriculum is built into the app. The parent picks a topic and does not upload a document.
- **2 January 2027:** the MVP covers NZ Years 6 and 7, which match US Grades 5 and 6. Year 6 comes first, so these sheets are for Year 6.

## Result

Not measured yet.
