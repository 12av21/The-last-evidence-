import pino from 'pino';

export const logger = pino({
  name: 'the-last-evidence-backend',
  level: process.env.NODE_ENV === 'test' ? 'silent' : 'info',
  redact: {
    paths: ['req.headers.authorization', 'req.headers["x-dedicated-server-key"]', 'receiptToken'],
    censor: '[REDACTED]'
  }
});
