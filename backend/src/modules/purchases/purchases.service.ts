import crypto from 'node:crypto';
import { AppError } from '../../infra/errors.js';
import { IBackendStore } from '../../infra/store.js';

export interface GooglePlayVerificationInput {
  packageName: string;
  productId: string;
  receiptToken: string;
  signatureBase64?: string;
}

export interface IGooglePlayReceiptVerifier {
  verifyReceipt(input: GooglePlayVerificationInput): Promise<boolean>;
}

const COIN_PACK_CATALOG: Record<string, number> = {
  coin_pack_small: 500,
  coin_pack_medium: 1500,
  coin_pack_vip: 5000
};

export class RsaGooglePlayReceiptVerifier implements IGooglePlayReceiptVerifier {
  constructor(
    private readonly expectedPackageName: string,
    private readonly rsaPublicKeyPem?: string
  ) {}

  public async verifyReceipt(input: GooglePlayVerificationInput): Promise<boolean> {
    if (input.packageName !== this.expectedPackageName) {
      return false;
    }

    if (!this.rsaPublicKeyPem || this.rsaPublicKeyPem.trim().length === 0) {
      // Public billing key not configured on server; fail closed in production.
      return false;
    }

    if (!input.signatureBase64 || input.signatureBase64.trim().length === 0) {
      return false;
    }

    try {
      const verifier = crypto.createVerify('RSA-SHA1');
      verifier.update(`${input.packageName}:${input.productId}:${input.receiptToken}`);
      verifier.end();
      return verifier.verify(this.rsaPublicKeyPem, input.signatureBase64, 'base64');
    } catch {
      return false;
    }
  }
}

export class PurchasesService {
  constructor(
    private readonly store: IBackendStore,
    private readonly verifier: IGooglePlayReceiptVerifier
  ) {}

  public async verifyAndGrantGooglePlayPurchase(
    userId: string,
    input: GooglePlayVerificationInput
  ): Promise<{ productId: string; coinsAdded: number; newCoinBalance: number }> {
    const coinsToAdd = COIN_PACK_CATALOG[input.productId];
    if (!coinsToAdd) {
      throw new AppError(400, 'Unknown IAP productId', 'UNKNOWN_PRODUCT');
    }

    const alreadyUsed = await this.store.hasPurchaseReceipt(input.receiptToken);
    if (alreadyUsed) {
      throw new AppError(409, 'Receipt token already redeemed', 'REPLAY_RECEIPT_DETECTED');
    }

    const valid = await this.verifier.verifyReceipt(input);
    if (!valid) {
      throw new AppError(403, 'Invalid or unverified Google Play receipt', 'INVALID_RECEIPT');
    }

    const updated = await this.store.recordVerifiedPurchaseAndGrantCoins({
      userId,
      productId: input.productId,
      receiptToken: input.receiptToken,
      coinsToAdd
    });

    return {
      productId: input.productId,
      coinsAdded: coinsToAdd,
      newCoinBalance: updated.coins
    };
  }
}
