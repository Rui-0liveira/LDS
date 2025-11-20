FROM node:18-alpine

WORKDIR /app

# Install dependencies
COPY package*.json ./
# Use npm install because `npm ci` requires a package-lock.json which isn't present
RUN npm install --silent
# Install angular cli globally for dev server
RUN npm install -g @angular/cli@16 --silent

COPY . .

EXPOSE 4200

# Use serve script for proper routing
CMD ["ng", "serve", "--host", "0.0.0.0", "--disable-host-check", "--poll", "2000"]
