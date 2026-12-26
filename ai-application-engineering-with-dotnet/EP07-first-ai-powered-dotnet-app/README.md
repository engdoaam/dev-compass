# EP07 — Build Your First AI-Powered .NET Application

[Watch on YouTube](https://youtu.be/YhybxXt0kgo) · [Course playlist](https://www.youtube.com/playlist?list=PLK6ZZZ_AYEks)

First episode of Phase 02, **AI Application Engineering with .NET**.

بنبني AI Support Ticket Assistant بـ C# و.NET 10، ونتابع الـ Request من التطبيق للخدمة في تلات حالات: نجاح، وفشل الخدمة، وإلغاء الطلب.

> **Offline mock:** the .NET code is real, but no AI model runs. A fake HTTP handler returns fixed responses, so you need no API key, no provider account and no credits.

- [C# source and execution instructions](SourceCode/README.md)
- [Interview questions and answers](Interview.md)
- [Assignment: handle HTTP 400](SourceCode/Assignment/README.md) · [Suggested solution](SourceCode/Assignment/SOLUTION.md)
- [Bonus: prove cancellation reaches the handler](SourceCode/Bonus/README.md) · [Suggested solution](SourceCode/Bonus/SOLUTION.md)
- Subtitles: [Arabic](Subtitles/EP07_AR.srt) · [English](Subtitles/EP07_EN.srt). Each file is timed to the audio track in its own language.

## Quick start

From `SourceCode`, with the .NET 10 SDK installed:

```bash
dotnet run --project DevCompass.EP07 -- success
dotnet run --project DevCompass.EP07 -- unavailable
dotnet run --project DevCompass.EP07 -- cancel
dotnet test DEV_COMPASS_EP07.slnx
```

`unavailable` ends with exit code 1 on purpose: it demonstrates a controlled failure.
