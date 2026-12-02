import labResults from "@/app/lab-results/page";

export const ROUTES = {
    login: "/",
    register: "/register/personal",
    forgotPassword: "/forgot-password",
    otp: "/otp",
    resetPassword: "/reset-password",
    dashboard: "/dashboard",
    access: "/dashboard/access",
    newTests:"/lab-results/new-tests",
    labResults:"/lab-results",
    newTestsFirstStep:"/lab-results/new-tests/step1",
    newTestsSecondStep:"/lab-results/new-tests/step2",
} as const;