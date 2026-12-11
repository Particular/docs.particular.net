---
title: Custom Recoverability
summary: Use a custom recoverability policy to decide how failed messages are retried, based on the exception type.
reviewed: 2026-12-11
component: Core
redirects:
- nservicebus/nservicebus-step-by-step-guide-custom-recoverability
related:
- nservicebus/recoverability
- nservicebus/recoverability/custom-recoverability-policy
- samples/errorhandling
- samples/faulttolerance

---

This sample demonstrates how to use a custom recoverability policy. The default recoverability policy is invoked when a specific exception type is thrown, and in all other cases, a custom recoverability action is used.

downloadbutton

## Sample structure

The sample contains three projects:

- Shared - The Shared project is for shared classes including message definitions
- Client - A console application responsible for sending the messages.
- Server - A console application responsible for receiving the messages from the client.

## Running the sample

To start, the sample is configured to run without failing:

1. Run the solution. Two console applications start, the Client and the Server.
1. In the Client console, press "Enter" to send a message.
1. In the Server console, this message is received and an entry is logged in the console.

### Client output

```text
Press enter to send a message
Press any key to exit
Sent a message with id: 87283b82a892456d81eb1bfa05fb72e2
```

### Server output

```text
info: MyHandler[0]
      Message received. Id: 87283b82a892456d81eb1bfa05fb72e2
```

## Fault tolerance with custom recoverability

In the 'Server' application, open `Program.cs`. There is a custom policy `MyCustomRetryPolicy` where the default NServiceBus [recoverability policy](/nservicebus/recoverability/) is invoked when an `ArgumentNullException` is thrown. In all other cases, the message is not retried and is moved directly to the error queue.

snippet: mycustomretrypolicy

The custom policy is added to the recoverability configuration as follows:

snippet: addcustompolicy

Before a message is moved to the error queue, the sample overrides the `NServiceBus.ExceptionInfo.Message` header to show how the headers of failed messages can be customized:

snippet: addcustomheaders

## Make the handler fail

In the 'Server' application, open `MyHandler.cs`. Uncomment the `throw new System.ArgumentNullException` line.

snippet: MyHandler

As per the custom recoverability policy, when the solution is run, the exception is thrown and the default [recoverability policy](/nservicebus/recoverability/) is invoked before the message is finally moved to the error queue.

### Server output

```text
info: NServiceBus.ImmediateRetry[0]
      Immediate Retry is going to retry message '1e0d3ee9-3ab0-4be9-bf45-b0330060b9e8' because of an exception:
      System.ArgumentNullException: Value cannot be null. (Parameter 'Uh oh - something went wrong....')
         at MyHandler.Handle(MyMessage message, IMessageHandlerContext context)

warn: NServiceBus.DelayedRetry[0]
      Delayed Retry will reschedule message '1e0d3ee9-3ab0-4be9-bf45-b0330060b9e8' after a delay of 00:00:10 because of an exception:
      System.ArgumentNullException: Value cannot be null. (Parameter 'Uh oh - something went wrong....')
         at MyHandler.Handle(MyMessage message, IMessageHandlerContext context)

fail: NServiceBus.MoveToError[0]
      Moving message '1e0d3ee9-3ab0-4be9-bf45-b0330060b9e8' to the error queue 'error' because processing failed due to an exception:
      System.ArgumentNullException: Value cannot be null. (Parameter 'Uh oh - something went wrong....')
```

Delayed retries can be turned off by uncommenting the following lines in the Server `Program.cs`:

snippet: disable

Now when the sample is re-run, the message is sent to the error queue without the delayed retries after successive immediate retries.

Now, in the "Server" application, open `MyHandler.cs`. Comment out the `throw new System.ArgumentNullException` line and uncomment the `throw new System.DivideByZeroException` line. When the solution is run and the exception is thrown, the message is moved directly to the error queue without any retries, as per the custom policy.

```text
fail: NServiceBus.MoveToError[0]
      Moving message 'e6bd7712-cf5a-4927-923e-b0330065571a' to the error queue 'error' because processing failed due to an exception:
      System.DivideByZeroException: DivideByZeroException - something went wrong....
         at MyHandler.Handle(MyMessage message, IMessageHandlerContext context)
```
