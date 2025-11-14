# Imagem Node com Angular CLI
FROM node:18-alpine

WORKDIR /app

# Instala Angular CLI globalmente
RUN npm install -g @angular/cli

# Copia package.json e package-lock.json
COPY package*.json ./
RUN npm install

# Copia todo o código
COPY . .

# Exponha a porta padrão do Angular (4200)
EXPOSE 4200

# Comando para rodar o Angular em dev mode
CMD ["ng", "serve", "--host", "0.0.0.0"]
