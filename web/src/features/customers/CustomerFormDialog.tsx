import { useMutation, useQueryClient } from '@tanstack/react-query';
import { useState, type FormEvent } from 'react';
import { ApiError } from '@/api/client';
import { customersApi } from '@/api/endpoints';
import { queryKeys } from '@/api/queries';
import type { Customer } from '@/api/types';
import { Button } from '@/components/ui/Button';
import { Dialog } from '@/components/ui/Dialog';
import { InlineError } from '@/components/ui/Feedback';
import { Field, Input } from '@/components/ui/Form';
import { useToast } from '@/components/ui/Toast';
import { errorMessageFor } from '@/lib/labels';
import { isValidEmail, isValidNationalId, isValidPersonName, isValidPhone } from '@/lib/validation';

interface CustomerFormDialogProps {
  open: boolean;
  onClose: () => void;
  customer?: Customer;
  onSaved?: (customer: Customer) => void;
}

type FormValues = {
  firstName: string;
  lastName: string;
  email: string;
  phoneNumber: string;
  nationalId: string;
};

type FormErrors = Partial<Record<keyof FormValues, string>>;

function initialValues(customer?: Customer): FormValues {
  return {
    firstName: customer?.firstName ?? '',
    lastName: customer?.lastName ?? '',
    email: customer?.email ?? '',
    phoneNumber: customer?.phoneNumber ?? '+90',
    nationalId: '',
  };
}

function validate(values: FormValues, isNew: boolean): FormErrors {
  const errors: FormErrors = {};
  if (!isValidPersonName(values.firstName)) {
    errors.firstName = 'Geçerli bir ad girin.';
  }
  if (!isValidPersonName(values.lastName)) {
    errors.lastName = 'Geçerli bir soyad girin.';
  }
  if (!isValidEmail(values.email)) {
    errors.email = 'Geçerli bir e-posta adresi girin.';
  }
  if (!isValidPhone(values.phoneNumber)) {
    errors.phoneNumber = 'Uluslararası biçimde girin, ör. +905321234567.';
  }
  if (isNew && !isValidNationalId(values.nationalId)) {
    errors.nationalId = 'Geçerli bir T.C. kimlik numarası girin.';
  }
  return errors;
}

function CustomerForm({ customer, onClose, onSaved }: Omit<CustomerFormDialogProps, 'open'>) {
  const isNew = !customer;
  const queryClient = useQueryClient();
  const { notify } = useToast();
  const [values, setValues] = useState<FormValues>(() => initialValues(customer));
  const [errors, setErrors] = useState<FormErrors>({});
  const [formError, setFormError] = useState<string | null>(null);

  const mutation = useMutation({
    mutationFn: (input: FormValues) => {
      const profile = {
        firstName: input.firstName.trim(),
        lastName: input.lastName.trim(),
        email: input.email.trim(),
        phoneNumber: input.phoneNumber.trim(),
      };
      return customer
        ? customersApi.update(customer.id, profile, customer.version)
        : customersApi.create({ ...profile, nationalId: input.nationalId.trim() });
    },
    onSuccess: async (saved) => {
      queryClient.setQueryData(queryKeys.customer(saved.id), saved);
      await queryClient.invalidateQueries({ queryKey: queryKeys.customers });
      notify({
        tone: 'success',
        title: isNew ? 'Müşteri oluşturuldu' : 'Müşteri güncellendi',
        description: `${saved.firstName} ${saved.lastName}`,
      });
      onSaved?.(saved);
      onClose();
    },
    onError: (error) => {
      if (error instanceof ApiError) {
        setErrors((current) => ({ ...current, ...error.fieldErrors() }));
        setFormError(errorMessageFor(error.code, error.message));
      } else {
        setFormError('Kayıt sırasında beklenmeyen bir hata oluştu.');
      }
    },
  });

  const update = (field: keyof FormValues) => (event: { target: { value: string } }) => {
    setValues((current) => ({ ...current, [field]: event.target.value }));
    setErrors((current) => ({ ...current, [field]: undefined }));
  };

  const submit = (event: FormEvent) => {
    event.preventDefault();
    const found = validate(values, isNew);
    setErrors(found);
    setFormError(null);
    if (Object.keys(found).length === 0) {
      mutation.mutate(values);
    }
  };

  return (
    <form id="customer-form" onSubmit={submit} noValidate className="space-y-4">
      <div className="grid gap-4 sm:grid-cols-2">
        <Field label="Ad" htmlFor="firstName" error={errors.firstName}>
          <Input
            id="firstName"
            value={values.firstName}
            onChange={update('firstName')}
            invalid={Boolean(errors.firstName)}
            autoFocus
          />
        </Field>
        <Field label="Soyad" htmlFor="lastName" error={errors.lastName}>
          <Input id="lastName" value={values.lastName} onChange={update('lastName')} invalid={Boolean(errors.lastName)} />
        </Field>
      </div>
      <Field label="E-posta" htmlFor="email" error={errors.email}>
        <Input id="email" type="email" value={values.email} onChange={update('email')} invalid={Boolean(errors.email)} />
      </Field>
      <Field label="Telefon" htmlFor="phoneNumber" error={errors.phoneNumber} hint="Ülke koduyla, boşluksuz">
        <Input
          id="phoneNumber"
          inputMode="tel"
          value={values.phoneNumber}
          onChange={update('phoneNumber')}
          invalid={Boolean(errors.phoneNumber)}
        />
      </Field>
      {isNew && (
        <Field
          label="T.C. kimlik numarası"
          htmlFor="nationalId"
          error={errors.nationalId}
          hint="Kayıttan sonra değiştirilemez ve maskelenerek gösterilir."
        >
          <Input
            id="nationalId"
            inputMode="numeric"
            maxLength={11}
            value={values.nationalId}
            onChange={update('nationalId')}
            invalid={Boolean(errors.nationalId)}
            className="tabular tracking-wider"
          />
        </Field>
      )}
      {formError && <InlineError message={formError} />}
      <div className="flex justify-end gap-2 pt-2">
        <Button variant="secondary" onClick={onClose}>
          Vazgeç
        </Button>
        <Button type="submit" loading={mutation.isPending}>
          {isNew ? 'Müşteri oluştur' : 'Değişiklikleri kaydet'}
        </Button>
      </div>
    </form>
  );
}

export function CustomerFormDialog({ open, onClose, customer, onSaved }: CustomerFormDialogProps) {
  return (
    <Dialog
      open={open}
      onClose={onClose}
      title={customer ? 'Müşteriyi düzenle' : 'Yeni müşteri'}
      description={
        customer ? 'İletişim bilgilerini güncelleyin.' : 'Kimlik ve iletişim bilgileriyle yeni bir müşteri kaydı açın.'
      }
    >
      <CustomerForm customer={customer} onClose={onClose} onSaved={onSaved} />
    </Dialog>
  );
}
