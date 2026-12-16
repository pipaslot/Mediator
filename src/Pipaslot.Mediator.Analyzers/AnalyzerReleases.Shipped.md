; Shipped analyzer releases
; https://github.com/dotnet/roslyn-analyzers/blob/main/src/Microsoft.CodeAnalysis.Analyzers/ReleaseTrackingAnalyzers.Help.md

## Release 9.2.0

### New Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|-------
PIPMED006 | Usage | Warning | UnguardedUnhandledCallAnalyzer, see https://github.com/pipaslot/Mediator/wiki/5.-Mediator-API#unhandled-call-outside-of-trycatch-pipmed006-pipmed007
PIPMED007 | Usage | Warning | UnguardedUnhandledCallAnalyzer, see https://github.com/pipaslot/Mediator/wiki/5.-Mediator-API#unhandled-call-outside-of-trycatch-pipmed006-pipmed007

## Release 9.0.0

### New Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|-------
PIPMED001 | Usage | Warning | CatchAllMiddlewareAnalyzer, see https://github.com/pipaslot/Mediator/wiki/6.2.-Exception-handling#migrating-from-a-catch-all-errorhandlingmiddleware
PIPMED002 | Usage | Warning | IgnoredMediatorResponseAnalyzer, see https://github.com/pipaslot/Mediator/wiki/5.-Mediator-API#discarding-the-response-pipmed002
PIPMED003 | Usage | Warning | HandlerAuthorizationTypeMismatchAnalyzer, see https://github.com/pipaslot/Mediator/wiki/7.-Authorization#keeping-the-authorized-action-in-sync-with-the-handled-action-pipmed003
PIPMED004 | Usage | Warning | OrphanedAuthorizeMethodAnalyzer, see https://github.com/pipaslot/Mediator/wiki/7.-Authorization#authorize-methods-need-to-implement-an-authorization-interface-pipmed004
PIPMED005 | Usage | Warning | MixedAuthorizationMechanismAnalyzer, see https://github.com/pipaslot/Mediator/wiki/7.-Authorization#keep-authorization-for-an-actionhandler-pair-in-one-place-pipmed005

