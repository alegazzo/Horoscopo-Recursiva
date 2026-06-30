# ADR 0004 — Library Choices (License-Aware)

**Status**: Accepted  
**Date**: 2026-06-29

## Context

Several popular .NET libraries changed to commercial licenses in 2025. A senior developer must know about this and make justified choices.

## License Changes (2025)

| Library           | Old License | New License (2025)                           |
|-------------------|-------------|----------------------------------------------|
| MediatR           | MIT         | Commercial (free for <$5M revenue)           |
| AutoMapper        | MIT         | Commercial (free for <$5M revenue)           |
| MassTransit       | Apache 2.0  | Commercial (free tier available)             |
| FluentAssertions  | Apache 2.0  | Commercial (free for open-source projects)   |
| Moq               | BSD-3       | Still free, but SponsorLink controversy 2023 |

## Decisions

### Instead of MediatR → Custom IDispatcher

~50 lines of code. Shows understanding of the Mediator pattern itself (not just the library). Clean, zero license risk. See `docs/adr/0005`.

### Instead of AutoMapper → Mapster

Mapster is MIT-licensed, actively maintained, and has similar API to AutoMapper. Used only in the Infrastructure→Application mapping layer. Alternative: manual extension methods on domain entities (also valid, chosen for 1-2 mappings).

### Instead of FluentAssertions → Shouldly

Shouldly is MIT-licensed and provides readable assertion messages:
```csharp
result.IsSuccess.ShouldBeTrue();
result.Value.Username.ShouldBe("johndoe");
```

### Instead of Moq → NSubstitute

NSubstitute is MIT-licensed. Clean API for mocking interfaces:
```csharp
var client = Substitute.For<IHoroscopeApiClient>();
client.GetHoroscopeAsync(Arg.Any<string>(), ...).Returns(Result<string>.Success("..."));
```

## Interview Talking Point

> "I chose Mapster over AutoMapper and NSubstitute over Moq because AutoMapper and FluentAssertions changed to commercial licenses in 2025. For a production project, even the <$5M free tier requires tracking revenue thresholds. The custom mediator replaces MediatR while demonstrating understanding of the pattern — and it's 50 lines I can explain line by line."

## Consequences

- No surprise license discussions during code review
- Custom mediator is a talking point, not a liability
- All test and mapping libraries have clear MIT licenses
