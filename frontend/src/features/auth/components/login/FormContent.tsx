"use client";

import { useState, type SyntheticEvent } from "react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import FormButtons from "@/features/auth/components/login/FormButtons";
import FormInputs from "@/features/auth/components/login/FormInputs";
import FormAlert from "@/features/auth/components/ui/FormAlert";
import { useFormFields } from "@/features/auth/lib/useFormFields";
import { login } from "@/features/auth/lib/auth";
import {
    GENERIC_ERROR,
    NETWORK_ERROR,
    TOO_MANY_ERROR,
    WRONG_PASSWORD_ERROR,
    validateLoginPassword,
    validateNationalId,
} from "@/features/auth/lib/validators";
import { ROUTES } from "@/lib/routes";
import { getDoctorKind, homeRouteFor } from "@/lib/auth/role";

function getSafeReturnTo(): string | null {
    if (typeof window === "undefined") return null;

    const value = new URLSearchParams(window.location.search).get("returnTo");

    if (!value) return null;
    if (!value.startsWith("/") || value.startsWith("//") || value.includes("\\")) {
        return null;
    }

    return value;
}

function FormContent() {
    const router = useRouter();
    const [formError, setFormError] = useState("");
    const [loading, setLoading] = useState(false);

    const { values, errors, onChange, onBlur, validateAll, focusField } = useFormFields(
    { nationalId: "", password: "" },
    { nationalId: validateNationalId, password: validateLoginPassword },
    { nationalId: "national-id", password: "password" }
);

    const handleChange = (field: "nationalId" | "password", value: string) => {
        setFormError("");
        onChange(field, value);
    };

    const handleSubmit = async (e: SyntheticEvent<HTMLFormElement>) => {
        e.preventDefault();
        if (loading) return;
        setFormError("");
        if (!validateAll()) return;

        setLoading(true);
        const result = await login(values.nationalId, values.password);
        setLoading(false);

        if (result.ok) {
            router.push(getSafeReturnTo() ?? homeRouteFor(getDoctorKind()));
            return;
        }
        if (result.reason === "invalid_credentials") {
            setFormError(WRONG_PASSWORD_ERROR);
            return focusField("nationalId");
        }
        setFormError(
            result.reason === "too_many"
                ? TOO_MANY_ERROR
                : result.reason === "network"
                ? NETWORK_ERROR
                : GENERIC_ERROR
        );
    };

    return (
        <form
            onSubmit={handleSubmit}
            noValidate
            className="flex w-full flex-col items-start justify-center gap-10 "
        >
            <div className="flex w-full flex-col items-start gap-5">
                <FormInputs
                    values={values}
                    errors={errors}
                    onChange={handleChange}
                    onBlur={onBlur}
                    passwordAction={
                        <Link
                            href={ROUTES.forgotPassword}
                            className="text-xs leading-4.5 font-normal text-brand-blue underline"
                        >
                            نسيت كلمة المرور؟
                        </Link>
                    }
                />
            </div>

            <div className="flex w-full flex-col gap-4">
                {formError && <FormAlert message={formError} />}
                <FormButtons loading={loading} />
            </div>
        </form>
    );
}

export default FormContent;