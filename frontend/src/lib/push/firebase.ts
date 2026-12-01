export const firebaseConfig = {
  apiKey: process.env.NEXT_PUBLIC_FIREBASE_API_KEY ?? "AIzaSyAqQmOwKOm2CrJgkSG5mJhRPiXpXHAiaX0",
  authDomain: process.env.NEXT_PUBLIC_FIREBASE_AUTH_DOMAIN ?? "sejily-app.firebaseapp.com",
  projectId: process.env.NEXT_PUBLIC_FIREBASE_PROJECT_ID ?? "sejily-app",
  storageBucket: process.env.NEXT_PUBLIC_FIREBASE_STORAGE_BUCKET ?? "sejily-app.firebasestorage.app",
  messagingSenderId: process.env.NEXT_PUBLIC_FIREBASE_SENDER_ID ?? "934601946958",
  appId: process.env.NEXT_PUBLIC_FIREBASE_APP_ID ?? "1:934601946958:web:21ac2deae69128d828501f",
};

export const VAPID_KEY =
  process.env.NEXT_PUBLIC_FIREBASE_VAPID_KEY ??
  "BKXjHorHqUsfFykqfttEuHnVBmeY1IaeZtig_lW8AbmECY9DW893lAXY32o4ooA8jS1CjwqP2oKlwGZFkBt2WDs";
