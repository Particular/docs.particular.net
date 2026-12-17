To monitor the rate of messages that the endpoint processes, use the following metric:

- `nservicebus.messaging.processing_attempts`

The metric counts each attempt to process a message. A failed attempt has the `error.type` tag, which contains the type of the exception. An attempt without the `error.type` tag is a successfully processed message.
