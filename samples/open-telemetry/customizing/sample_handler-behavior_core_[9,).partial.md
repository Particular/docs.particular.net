A behavior in the handler pipeline catches a custom business exception. The behavior adds the "reason code" of the exception as a tag on the handler span that NServiceBus creates.

snippet: add-tags-from-handler-behavior
