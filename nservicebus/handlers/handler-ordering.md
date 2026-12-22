---
title: Handler Ordering
summary: Controlling the order in which handlers are executed
reviewed: 2026-09-25
component: Core
redirects:
- nservicebus/how-do-i-specify-the-order-in-which-handlers-are-invoked
- nservicebus/handler-ordering
---

In the past, message handlers used to be the only way to implement cross-cutting concerns like authentication, authorization, and certain kinds of validation. As those concerns needed to be applied before any other logic, it was necessary to run those handlers before all other message handlers. These message handler classes implemented `IHandleMessages<IMessage>` or `IHandleMessages<Object>` so that they would handle all incoming messages.

> [!WARNING]
> It is now recommended to plug into the [message handling pipeline](/nservicebus/pipeline/) to implement these cross-cutting concerns.

If it is not possible to migrate this kind of functionality out of message handlers, the order in which they will be executed can be specified.

> [!NOTE]
> Consult the [data access guidelines](/nservicebus/handlers/accessing-data.md) when multiple handlers for the same message need to participate in the same transaction.

#### Specifying one handler to run first

snippet: HandlerOrderingWithFirst

#### Specifying multiple handlers to run in order

snippet: HandlerOrderingWithMultiple

partial: add-handler