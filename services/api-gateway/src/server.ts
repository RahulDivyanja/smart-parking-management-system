import { createApp } from './app';
import { loadConfig } from './config/env';

const config = loadConfig();
const app = createApp(config);

app.listen(config.port, () => {
  console.log(`ParkEase API Gateway listening on http://localhost:${config.port}`);
  console.log(`Swagger Docs available at http://localhost:${config.port}/api-docs`);
});
