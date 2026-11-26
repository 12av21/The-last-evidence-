import 'dotenv/config';
import { loadEnv } from './config/env.js';
import { logger } from './infra/logger.js';
import { createApp } from './server.js';

const env = loadEnv();
const app = createApp({ env });

const server = app.listen(env.PORT, () => {
  logger.info({ port: env.PORT, nodeEnv: env.NODE_ENV }, 'The Last Evidence backend listening');
});

function shutdown(signal: string): void {
  logger.info({ signal }, 'Shutting down backend server gracefully');
  server.close(() => {
    logger.info('HTTP server closed');
    process.exit(0);
  });
}

process.on('SIGINT', () => shutdown('SIGINT'));
process.on('SIGTERM', () => shutdown('SIGTERM'));
