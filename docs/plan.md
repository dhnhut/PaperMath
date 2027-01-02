# PaperMath plan

Approved on 31 December 2026. This is the only current plan. Jira holds the status of each task.

## Goal

PaperMath is a website where children practise math on paper. The app uses AI to read the work, and normal code marks it and picks the next practice. Parents guide younger children, and later students can log in themselves. It is web only, with no phone app.

The first target is a working MVP online by 31 January 2027. The MVP is one full loop: print a math worksheet, write on paper, take a photo, and get a score with the next topic to practise.

The plan is based on these facts:

- **Technology:** .NET on Azure. The reasons are in [ADR 0001](adr/0001-dotnet-on-azure.md).
- **First users:** a small group of real children and their parents. The MVP covers NZ Years 6 and 7, which match US Grades 5 and 6. Year 6 comes first.
- **Content:** the NZ curriculum is built into the app, and the parent picks a topic. Nobody needs to upload a curriculum document. US K12 comes in the last phase.

## Phases

There is a short setup phase (phase 0) and six product phases. The hardest part, reading handwriting, is tested first.

| Phase                               | When (2027)                 | What we build                                                                                                                                                                                                                           | Done when                                                                                                                                                         |
| ----------------------------------- | --------------------------- | --------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | ----------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| **0. Set up the process and tools** | Before 4 January            | Connect Jira and GitHub, and check every change automatically.                                                                                                                                                                          | Every pull request has a Jira key and shows on its Jira issue. `main` accepts only pull requests with green checks. The process is written in [sdlc.md](sdlc.md). |
| **1. Test the risky part**          | 4 to 10 January             | Make one Year 6 worksheet, collect about 20 finished pages, and see how well Azure reads them from a small C# program. Check the topics against the official curriculum.                                                                | We know the reading accuracy and have chosen the reading method.                                                                                                  |
| **2. Build the MVP**                | 11 to 31 January            | Build the full loop for the four topics and put it online, with automatic tests and deployment from the first day. A simple child picker gives each child a separate profile and progress. The site is private and has no login screen. | Real children have finished Year 6 worksheets, and the live site gives a correct score for them.                                                                  |
| **3. Make it ready to show**        | 1 to 14 February            | Add parent login with Google only, monitoring and a cost limit. Write the README and record a short demo video. There is no public demo button.                                                                                         | A visitor can understand the product and its design in five minutes from the README and the video.                                                                |
| **4. Improve**                      | 15 February to end of March | Add one useful feature at a time. Examples are more topics, email and password login if it is needed, and AI hints for the parent to read aloud, which never give the final answer.                                                     | Each new feature is live and described in the README.                                                                                                             |
| **5. Student accounts**             | After March                 | Students log in and see the whole curriculum and their progress. Under 16, only a parent can create the account.                                                                                                                        | To be written before this phase starts.                                                                                                                           |
| **6. Open to more people**          | Later                       | Add US K12 content and a small admin panel. From age 16, students can use all features without a parent. The admin panel can change this age.                                                                                           | To be written before this phase starts.                                                                                                                           |

If time is short in phase 2, Year 6 is finished first. Year 7, word problems and the next-topic advice can come later.

More detail:

- [Phase 1: test the handwriting reading](design/reading-test.md)
- [Login for each phase](design/login.md)
- [Ideas for later](design/ideas.md)
- [Logo, colours and font](brand/README.md)

## Main features

The first version has five features. The child never needs a screen.

1. **Choose:** the parent picks a child, a built-in NZ topic, a level and the number of questions.
2. **Print:** the app makes an A4 PDF with clear answer boxes, a page code and a separate answer key.
3. **Scan:** the parent takes a photo of the finished page with a phone, or types the answers if the photo is not clear.
4. **Score:** the app marks each answer. If it cannot read an answer well, it asks the parent.
5. **Next step:** the app shows each child's weak topics and offers a new worksheet for them.

The first topics are place value, addition and subtraction, multiplication, and division with remainders. All of them are in the Ministry of Education's [Year 6 guide for parents](https://www.education.govt.nz/parents-and-caregivers/schools-year-0-13/parent-portal/guide-for-the-new-zealand-curriculum-years-0-to-8/year-6-new-zealand-curriculum/maths-and-statistics-in-year-6) or in a [Year 6 topic list for the 2026 NZ curriculum](https://marketing-cdn.3plearning.com/customer-resources/cad/apac/newzealand_curriculum_alignment_documents/nz_y6_scope_sequence_2026.pdf) made by Mathletics. Year 6 also has fractions, decimals and percentages. These can be added later. The Year 7 topics must be checked before we build them.

Not in the first version: payments, school accounts, a student login (phase 5), other subjects, and marking of long written working.

## Azure AI design

AI is used only for writing word problems and reading handwriting. Normal code makes the numbers and checks the answers, so an AI mistake cannot create a wrong answer key. The architecture and the tech stack are in [AGENTS.md](../AGENTS.md#architecture).

```mermaid
flowchart TB
    subgraph make["Half 1: make the worksheet"]
        direction LR
        choose["1. Choose<br/>Parent picks a<br/>built-in NZ topic"]
        questions["2. Questions<br/>Code makes numbers,<br/>AI writes word problems"]
        print["3. Print<br/>Answer boxes and<br/>corner codes"]
        choose --> questions --> print
    end

    paper["4. Paper and photo<br/>Child writes,<br/>parent takes photo"]

    subgraph mark["Half 2: mark the finished paper"]
        direction LR
        read["5. Read<br/>Azure AI reads<br/>the handwriting"]
        check["6. Parent checks<br/>Only the answers<br/>AI cannot read"]
        score["7. Score<br/>Code checks with<br/>the answer key"]
        next["8. Next step<br/>Weak topics, then<br/>back to step 1"]
        read -->|not sure| check
        check --> score
        read -->|sure| score
        score --> next
    end

    make --> paper
    paper --> mark

    classDef ai fill:#DCE8FF,stroke:#2563EB,stroke-width:2px,color:#14213D
    classDef normal fill:#FFFFFF,stroke:#6B7A99,stroke-width:1px,color:#14213D
    class questions,read ai
    class choose,print,paper,check,score,next normal
```

Blue boxes use Azure AI. White boxes use normal code, or a person does the step.

- **Reading:** [Azure Content Understanding](https://learn.microsoft.com/en-us/azure/ai-services/content-understanding/document/overview) reads handwriting and can return a confidence score. A low score sends that answer to the parent. Microsoft has a stable .NET package for it (`Azure.AI.ContentUnderstanding`). The service is [available in Australia East](https://learn.microsoft.com/en-us/azure/ai-services/content-understanding/language-region-support), but New Zealand North is not listed.
- **Writing:** a small GPT model in Microsoft Foundry, such as `gpt-6-luna`, writes the word problems. It [supports structured output](https://learn.microsoft.com/en-us/azure/foundry/foundry-models/concepts/models-sold-directly-by-azure), so the app can check each result.
- **Quality:** a test set of real worksheet photos measures how often the app reads and scores correctly. Every change to the AI must pass it.
- **Privacy:** no child name goes to the AI, and photos are deleted after scoring.

## Open questions

- Phase 3: should some visitors get a private test account, so they can try the real app?
- Where does the GPT model run? The [region list](https://learn.microsoft.com/en-us/azure/foundry/foundry-models/concepts/models-sold-directly-by-azure-region-availability) did not show it in Australia or New Zealand when we checked. This matters less because only topics and numbers go to that model, not photos.
